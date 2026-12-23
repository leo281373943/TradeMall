using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 西联汇款记录数据访问层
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

        public List<PaymentRecord> GetPending(int pageIndex, int pageSize, out int totalCount)
        {
            totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.PaymentRecords WHERE IsVerified = 0"));
            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT *, ROW_NUMBER() OVER (ORDER BY CreatedOn DESC) AS RowNum
                              FROM dbo.PaymentRecords WHERE IsVerified = 0
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";
            List<PaymentRecord> list = new List<PaymentRecord>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                SqlHelper.Param("@Start", start), SqlHelper.Param("@End", end)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<PaymentRecord>(reader));
            }
            return list;
        }

        /// <summary>最近已核验的汇款记录（留痕审计用）</summary>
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

        /// <summary>
        /// 核验汇款：标记记录为已核验，记录核验人，并将对应订单状态改为“已确认收款”（事务）。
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
