using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 支付记录数据访问层（西联汇款 + PayPal 标准支付）
    /// </summary>
    public class PaymentDAL
    {
        public List<PaymentRecord> GetByOrderId(int orderId)
        {
            string sql = "SELECT * FROM dbo.PaymentRecords WHERE OrderId = @OrderId ORDER BY CreatedOn DESC";
            List<PaymentRecord> list = new List<PaymentRecord>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@OrderId", orderId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<PaymentRecord>(reader));
            }
            return list;
        }

        /// <summary>待人工核验的西联汇款（PayPal 为自动核验，不进入此列表）</summary>
        public List<PaymentRecord> GetPending(int pageIndex, int pageSize, out int totalCount)
        {
            totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.PaymentRecords WHERE IsVerified = 0 AND PaymentMethod = 'WesternUnion'"));
            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT *, ROW_NUMBER() OVER (ORDER BY CreatedOn DESC) AS RowNum
                              FROM dbo.PaymentRecords
                              WHERE IsVerified = 0 AND PaymentMethod = 'WesternUnion'
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";
            List<PaymentRecord> list = new List<PaymentRecord>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                SqlHelper.Param("@Start", start), SqlHelper.Param("@End", end)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<PaymentRecord>(reader));
            }
            return list;
        }

        /// <summary>最近已核验的支付记录（含 PayPal，用于留痕审计）</summary>
        public List<PaymentRecord> GetVerified(int count)
        {
            string sql = "SELECT TOP " + count + " * FROM dbo.PaymentRecords WHERE IsVerified = 1 ORDER BY VerifiedOn DESC";
            List<PaymentRecord> list = new List<PaymentRecord>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<PaymentRecord>(reader));
            }
            return list;
        }

        public bool ExistsTransaction(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId)) return false;
            object result = SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.PaymentRecords WHERE TransactionId = @Txn",
                SqlHelper.Param("@Txn", transactionId));
            return Convert.ToInt32(result) > 0;
        }

        /// <summary>
        /// PayPal IPN 入账：事务内插入已核验记录并条件更新订单为“已确认收款”。
        /// 同一 txn_id 或订单状态已变更时返回 0（幂等，不重复计佣）。
        /// </summary>
        public int RecordPayPalPayment(int orderId, string txnId, string payerEmail,
            string paymentStatus, string currencyCode, decimal amount, string notes)
        {
            using (SqlConnection conn = new SqlConnection(SqlHelper.ConnectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    SqlCommand exists = conn.CreateCommand();
                    exists.Transaction = tran;
                    exists.CommandText = "SELECT COUNT(*) FROM dbo.PaymentRecords WHERE TransactionId = @Txn";
                    exists.Parameters.Add(SqlHelper.Param("@Txn", txnId));
                    if (Convert.ToInt32(exists.ExecuteScalar()) > 0)
                    {
                        tran.Rollback();
                        return 0;
                    }

                    // 仅当订单处于待付款或已提交 MTCN 时入账，防止越级与重复触发副作用
                    SqlCommand updateOrder = conn.CreateCommand();
                    updateOrder.Transaction = tran;
                    updateOrder.CommandText = @"UPDATE dbo.Orders
                        SET Status = @Status, UpdatedOn = GETDATE()
                        WHERE Id = @Id AND Status IN (@Pending, @Mtcn)";
                    updateOrder.Parameters.Add(SqlHelper.Param("@Status", (int)OrderStatus.PaymentVerified));
                    updateOrder.Parameters.Add(SqlHelper.Param("@Id", orderId));
                    updateOrder.Parameters.Add(SqlHelper.Param("@Pending", (int)OrderStatus.PendingPayment));
                    updateOrder.Parameters.Add(SqlHelper.Param("@Mtcn", (int)OrderStatus.MtcnSubmitted));
                    if (updateOrder.ExecuteNonQuery() <= 0)
                    {
                        tran.Rollback();
                        return 0;
                    }

                    SqlCommand insert = conn.CreateCommand();
                    insert.Transaction = tran;
                    insert.CommandText = @"INSERT INTO dbo.PaymentRecords
                        (OrderId, PaymentMethod, Mtcn, SenderName, Amount, TransactionId, PayerEmail,
                         PaymentStatus, CurrencyCode, IsVerified, VerifiedOn, VerifiedBy, Notes, CreatedOn)
                        VALUES
                        (@OrderId, 'PayPal', NULL, NULL, @Amount, @Txn, @PayerEmail,
                         @PaymentStatus, @CurrencyCode, 1, GETDATE(), 'PayPal-IPN', @Notes, GETDATE())";
                    insert.Parameters.Add(SqlHelper.Param("@OrderId", orderId));
                    insert.Parameters.Add(SqlHelper.Param("@Amount", amount));
                    insert.Parameters.Add(SqlHelper.Param("@Txn", txnId));
                    insert.Parameters.Add(SqlHelper.Param("@PayerEmail", (object)payerEmail ?? DBNull.Value));
                    insert.Parameters.Add(SqlHelper.Param("@PaymentStatus", (object)paymentStatus ?? DBNull.Value));
                    insert.Parameters.Add(SqlHelper.Param("@CurrencyCode", (object)currencyCode ?? DBNull.Value));
                    insert.Parameters.Add(SqlHelper.Param("@Notes", (object)notes ?? DBNull.Value));
                    insert.ExecuteNonQuery();

                    tran.Commit();
                    return orderId;
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
        }

        /// <summary>
        /// 核验西联汇款：标记记录为已核验，记录核验人，并将对应订单状态改为“已确认收款”（事务）。
        /// 返回本次核验对应的订单 Id；记录不存在或已核验时返回 0，调用方据此决定是否计佣。
        /// </summary>
        public int Verify(int paymentId, string notes, string verifiedBy)
        {
            using (SqlConnection conn = new SqlConnection(SqlHelper.ConnectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    SqlCommand getOrder = conn.CreateCommand();
                    getOrder.Transaction = tran;
                    getOrder.CommandText = "SELECT OrderId, IsVerified FROM dbo.PaymentRecords WHERE Id = @Id";
                    getOrder.Parameters.Add(SqlHelper.Param("@Id", paymentId));
                    int orderId = 0;
                    bool verified = false;
                    using (SqlDataReader reader = getOrder.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            orderId = reader.GetInt32(0);
                            verified = reader.GetBoolean(1);
                        }
                    }
                    // 记录不存在，或已经核验过，直接返回 0（不重复改状态、不重复计佣）
                    if (orderId <= 0 || verified)
                    {
                        tran.Rollback();
                        return 0;
                    }

                    SqlCommand verify = conn.CreateCommand();
                    verify.Transaction = tran;
                    verify.CommandText = @"UPDATE dbo.PaymentRecords SET IsVerified = 1, VerifiedOn = GETDATE(), Notes = @Notes, VerifiedBy = @VerifiedBy WHERE Id = @Id AND IsVerified = 0";
                    verify.Parameters.Add(SqlHelper.Param("@Id", paymentId));
                    verify.Parameters.Add(SqlHelper.Param("@Notes", notes));
                    verify.Parameters.Add(SqlHelper.Param("@VerifiedBy", verifiedBy));
                    verify.ExecuteNonQuery();

                    SqlCommand updateOrder = conn.CreateCommand();
                    updateOrder.Transaction = tran;
                    updateOrder.CommandText = "UPDATE dbo.Orders SET Status = @Status, UpdatedOn = GETDATE() WHERE Id = @Id";
                    updateOrder.Parameters.Add(SqlHelper.Param("@Status", (int)OrderStatus.PaymentVerified));
                    updateOrder.Parameters.Add(SqlHelper.Param("@Id", orderId));
                    updateOrder.ExecuteNonQuery();

                    tran.Commit();
                    return orderId;
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
        }
    }
}
