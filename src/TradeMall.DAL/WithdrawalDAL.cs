using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 分销商提现申请数据访问层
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

        public void Insert(int distributorId, decimal amount, string method, string account, string remark)
        {
            SqlHelper.ExecuteNonQuery(@"INSERT INTO dbo.WithdrawalRequests
                (DistributorId, Amount, PaymentMethod, PaymentAccount, Remark, Status)
                VALUES (@DistributorId, @Amount, @Method, @Account, @Remark, 0)",
                SqlHelper.Param("@DistributorId", distributorId),
                SqlHelper.Param("@Amount", amount),
                SqlHelper.Param("@Method", method),
                SqlHelper.Param("@Account", account),
                SqlHelper.Param("@Remark", remark));
        }

        /// <summary>
        /// 审核提现：通过时累加已提现金额并结算对应佣金记录（事务）
        /// </summary>
        public void Review(int withdrawalId, bool approve, string admin, string remark)
        {
            using (SqlConnection conn = new SqlConnection(SqlHelper.ConnectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    SqlCommand read = conn.CreateCommand();
                    read.Transaction = tran;
                    read.CommandText = "SELECT DistributorId, Amount, Status FROM dbo.WithdrawalRequests WHERE Id = @Id";
                    read.Parameters.Add(SqlHelper.Param("@Id", withdrawalId));
                    int distributorId = 0;
                    decimal amount = 0;
                    int status = -1;
                    using (SqlDataReader reader = read.ExecuteReader())
                    {
                        if (reader.Read()) { distributorId = reader.GetInt32(0); amount = reader.GetDecimal(1); status = reader.GetInt32(2); }
                    }
                    if (status != (int)WithdrawalStatus.Pending)
                    {
                        tran.Rollback();
                        return;
                    }

                    if (approve)
                    {
                        SqlCommand updateDist = conn.CreateCommand();
                        updateDist.Transaction = tran;
                        updateDist.CommandText = @"UPDATE dbo.Distributors
                                                   SET WithdrawnCommission = WithdrawnCommission + @Amount WHERE Id = @Id";
                        updateDist.Parameters.Add(SqlHelper.Param("@Amount", amount));
                        updateDist.Parameters.Add(SqlHelper.Param("@Id", distributorId));
                        updateDist.ExecuteNonQuery();

                        new CommissionDAL().MarkSettled(conn, tran, distributorId, amount, DateTime.Now);
                    }

                    SqlCommand updateReq = conn.CreateCommand();
                    updateReq.Transaction = tran;
                    updateReq.CommandText = @"UPDATE dbo.WithdrawalRequests
                                              SET Status = @Status, ReviewedBy = @Admin, ReviewedOn = GETDATE(), ReviewRemark = @Remark
                                              WHERE Id = @Id";
                    updateReq.Parameters.Add(SqlHelper.Param("@Status", approve ? (int)WithdrawalStatus.Paid : (int)WithdrawalStatus.Rejected));
                    updateReq.Parameters.Add(SqlHelper.Param("@Admin", admin));
                    updateReq.Parameters.Add(SqlHelper.Param("@Remark", remark));
                    updateReq.Parameters.Add(SqlHelper.Param("@Id", withdrawalId));
                    updateReq.ExecuteNonQuery();

                    tran.Commit();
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
