using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 分销商提现申请数据访问层
    /// 状态机：0 待审核 -> 3 审核通过·待打款 -> 1 已完成（管理员线下 PayPal 打款后系统自动转）；
    ///         0 / 3 -> 2 已拒绝（释放锁定金额）
    /// </summary>
    public class WithdrawalDAL
    {
        private const string SelectSql = @"SELECT w.*, d.Code AS DistributorCode, c.Name AS CustomerName
                                           FROM dbo.WithdrawalRequests w
                                           JOIN dbo.Distributors d ON d.Id = w.DistributorId
                                           JOIN dbo.Customers c ON c.Id = d.CustomerId";

        public List<WithdrawalRequest> GetByDistributor(int distributorId)
        {
            return GetList("WHERE w.DistributorId = @Id", SqlHelper.Param("@Id", distributorId));
        }

        public List<WithdrawalRequest> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            string where = statusFilter >= 0 ? "WHERE w.Status = @Status" : string.Empty;
            totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.WithdrawalRequests w " + where,
                statusFilter >= 0 ? SqlHelper.Param("@Status", statusFilter) : null));
            return GetList(where, pageIndex, pageSize,
                statusFilter >= 0 ? SqlHelper.Param("@Status", statusFilter) : null);
        }

        private List<WithdrawalRequest> GetList(string where, params SqlParameter[] parameters)
        {
            List<WithdrawalRequest> list = new List<WithdrawalRequest>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                SelectSql + " " + where + " ORDER BY w.CreatedOn DESC", parameters))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<WithdrawalRequest>(reader));
            }
            return list;
        }

        private List<WithdrawalRequest> GetList(string where, int pageIndex, int pageSize, params SqlParameter[] parameters)
        {
            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (SELECT w.*, d.Code AS DistributorCode, c.Name AS CustomerName,
                                 ROW_NUMBER() OVER (ORDER BY w.CreatedOn DESC) AS RowNum
                                 FROM dbo.WithdrawalRequests w
                                 JOIN dbo.Distributors d ON d.Id = w.DistributorId
                                 JOIN dbo.Customers c ON c.Id = d.CustomerId " + where + @") AS Paged
                           WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";
            List<SqlParameter> list = new List<SqlParameter>();
            if (parameters != null) list.AddRange(parameters);
            list.Add(SqlHelper.Param("@Start", start));
            list.Add(SqlHelper.Param("@End", end));
            List<WithdrawalRequest> result = new List<WithdrawalRequest>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, list.ToArray()))
            {
                while (reader.Read()) result.Add(SqlHelper.ToEntity<WithdrawalRequest>(reader));
            }
            return result;
        }

        /// <summary>统计指定分销商本自然月内占用申请次数的记录数（排除已拒绝）</summary>
        public int CountInCurrentMonth(int distributorId)
        {
            return Convert.ToInt32(SqlHelper.ExecuteScalar(
                @"SELECT COUNT(*) FROM dbo.WithdrawalRequests
                  WHERE DistributorId = @Id AND Status <> @Rejected
                    AND YEAR(CreatedOn) = YEAR(GETDATE()) AND MONTH(CreatedOn) = MONTH(GETDATE())",
                SqlHelper.Param("@Id", distributorId),
                SqlHelper.Param("@Rejected", (int)WithdrawalStatus.Rejected)));
        }

        public void Insert(int distributorId, decimal amount, string method, string account, string remark)
        {
            SqlHelper.ExecuteNonQuery(@"INSERT INTO dbo.WithdrawalRequests
                (DistributorId, Amount, PaymentMethod, PaymentAccount, Remark, Status, CreatedOn)
                VALUES (@DistributorId, @Amount, @Method, @Account, @Remark, 0, GETDATE())",
                SqlHelper.Param("@DistributorId", distributorId),
                SqlHelper.Param("@Amount", amount),
                SqlHelper.Param("@Method", method),
                SqlHelper.Param("@Account", account),
                SqlHelper.Param("@Remark", remark));
        }

        /// <summary>审核通过：0 待审核 -> 3 审核通过·待打款；仅锁定金额，暂不扣账</summary>
        public bool Approve(int withdrawalId, string admin, string remark)
        {
            return SqlHelper.ExecuteNonQuery(
                @"UPDATE dbo.WithdrawalRequests
                     SET Status = @NewStatus, ReviewedBy = @Admin, ReviewedOn = GETDATE(), ReviewRemark = @Remark
                   WHERE Id = @Id AND Status = @Expected",
                SqlHelper.Param("@NewStatus", (int)WithdrawalStatus.Approved),
                SqlHelper.Param("@Admin", admin),
                SqlHelper.Param("@Remark", remark),
                SqlHelper.Param("@Id", withdrawalId),
                SqlHelper.Param("@Expected", (int)WithdrawalStatus.Pending)) > 0;
        }

        /// <summary>拒绝：0 待审核 / 3 审核通过待打款 -> 2 已拒绝；释放锁定金额</summary>
        public bool Reject(int withdrawalId, string admin, string remark)
        {
            return SqlHelper.ExecuteNonQuery(
                @"UPDATE dbo.WithdrawalRequests
                     SET Status = @NewStatus, ReviewedBy = @Admin, ReviewedOn = GETDATE(), ReviewRemark = @Remark
                   WHERE Id = @Id AND Status IN (@Pending, @Approved)",
                SqlHelper.Param("@NewStatus", (int)WithdrawalStatus.Rejected),
                SqlHelper.Param("@Admin", admin),
                SqlHelper.Param("@Remark", remark),
                SqlHelper.Param("@Id", withdrawalId),
                SqlHelper.Param("@Pending", (int)WithdrawalStatus.Pending),
                SqlHelper.Param("@Approved", (int)WithdrawalStatus.Approved)) > 0;
        }

        /// <summary>
        /// 管理员线下 PayPal 打款后操作「已打款」：3 审核通过待打款 -> 1 已完成，
        /// 事务内累加已打款金额并结算对应佣金记录。
        /// </summary>
        public bool MarkPaid(int withdrawalId, string admin, string remark)
        {
            using (SqlConnection conn = new SqlConnection(SqlHelper.ConnectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    SqlCommand read = conn.CreateCommand();
                    read.Transaction = tran;
                    read.CommandText = @"SELECT DistributorId, Amount, Status FROM dbo.WithdrawalRequests WHERE Id = @Id";
                    read.Parameters.Add(SqlHelper.Param("@Id", withdrawalId));
                    int distributorId = 0;
                    decimal amount = 0;
                    int status = -1;
                    using (SqlDataReader reader = read.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            distributorId = reader.GetInt32(0);
                            amount = reader.GetDecimal(1);
                            status = reader.GetInt32(2);
                        }
                    }
                    if (status != (int)WithdrawalStatus.Approved)
                    {
                        tran.Rollback();
                        return false;
                    }

                    // 1. 累加已打款金额
                    SqlCommand updateDist = conn.CreateCommand();
                    updateDist.Transaction = tran;
                    updateDist.CommandText = @"UPDATE dbo.Distributors
                                               SET WithdrawnCommission = WithdrawnCommission + @Amount WHERE Id = @Id";
                    updateDist.Parameters.Add(SqlHelper.Param("@Amount", amount));
                    updateDist.Parameters.Add(SqlHelper.Param("@Id", distributorId));
                    updateDist.ExecuteNonQuery();

                    // 2. 结算对应到账佣金（Status 1 -> 3）
                    new CommissionDAL().MarkSettled(conn, tran, distributorId, amount, DateTime.Now);

                    // 3. 申请记录转为「已完成」，记录打款操作人与时间
                    SqlCommand updateReq = conn.CreateCommand();
                    updateReq.Transaction = tran;
                    updateReq.CommandText = @"UPDATE dbo.WithdrawalRequests
                                              SET Status = @Status, PaidOn = GETDATE(), PaidBy = @Admin,
                                                  ReviewRemark = @Remark
                                              WHERE Id = @Id AND Status = @Expected";
                    updateReq.Parameters.Add(SqlHelper.Param("@Status", (int)WithdrawalStatus.Paid));
                    updateReq.Parameters.Add(SqlHelper.Param("@Admin", admin));
                    updateReq.Parameters.Add(SqlHelper.Param("@Remark", string.IsNullOrEmpty(remark) ? "已通过 PayPal 线下打款" : remark));
                    updateReq.Parameters.Add(SqlHelper.Param("@Id", withdrawalId));
                    updateReq.Parameters.Add(SqlHelper.Param("@Expected", (int)WithdrawalStatus.Approved));
                    bool ok = updateReq.ExecuteNonQuery() == 1;

                    tran.Commit();
                    return ok;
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
