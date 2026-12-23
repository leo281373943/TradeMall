using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 推荐关系数据访问层
    /// </summary>
    public class ReferralDAL
    {
        public Referral GetByCustomer(int customerId)
        {
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.Referrals WHERE CustomerId = @CustomerId",
                SqlHelper.Param("@CustomerId", customerId)))
            {
                if (reader.Read())
                {
                    Referral referral = SqlHelper.ToEntity<Referral>(reader);
                    referral.Customer = new CustomerDAL().GetById(referral.CustomerId);
                    return referral;
                }
            }
            return null;
        }

        public List<Referral> GetByDistributor(int distributorId)
        {
            new CommissionDAL().ActivateMatured();
            string sql = @"SELECT r.*, c.Name AS CustomerName FROM dbo.Referrals r
                           JOIN dbo.Customers c ON c.Id = r.CustomerId
                           WHERE r.DistributorId = @DistributorId ORDER BY r.CreatedOn DESC";
            List<Referral> list = new List<Referral>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                SqlHelper.Param("@DistributorId", distributorId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Referral>(reader));
            }
            return list;
        }

        /// <summary>
        /// 绑定推荐关系（一个客户只绑定一次），在订单创建时调用
        /// </summary>
        public void Bind(int distributorId, int customerId, int orderId)
        {
            string sql = @"IF NOT EXISTS (SELECT 1 FROM dbo.Referrals WHERE CustomerId = @CustomerId)
                           INSERT INTO dbo.Referrals (DistributorId, CustomerId, FirstOrderId, CreatedOn)
                           VALUES (@DistributorId, @CustomerId, @OrderId, GETDATE())";
            SqlHelper.ExecuteNonQuery(sql,
                SqlHelper.Param("@DistributorId", distributorId),
                SqlHelper.Param("@CustomerId", customerId),
                SqlHelper.Param("@OrderId", orderId));
        }

        /// <summary>
        /// 成单后累加推荐关系业绩（在佣金事务中调用）
        /// </summary>
        public void AddSales(SqlConnection conn, SqlTransaction tran, int distributorId, int customerId,
                             int orderId, decimal amount, decimal commission)
        {
            SqlCommand cmd = conn.CreateCommand();
            cmd.Transaction = tran;
            cmd.CommandText = @"UPDATE dbo.Referrals
                                SET TotalOrders = TotalOrders + 1,
                                    TotalSales = TotalSales + @Amount,
                                    TotalCommission = TotalCommission + @Commission
                                WHERE DistributorId = @DistributorId AND CustomerId = @CustomerId";
            cmd.Parameters.Add(SqlHelper.Param("@Amount", amount));
            cmd.Parameters.Add(SqlHelper.Param("@Commission", commission));
            cmd.Parameters.Add(SqlHelper.Param("@DistributorId", distributorId));
            cmd.Parameters.Add(SqlHelper.Param("@CustomerId", customerId));
            cmd.ExecuteNonQuery();

            SqlCommand first = conn.CreateCommand();
            first.Transaction = tran;
            first.CommandText = @"UPDATE dbo.Referrals SET FirstOrderId = @OrderId
                                  WHERE DistributorId = @DistributorId AND CustomerId = @CustomerId
                                    AND FirstOrderId IS NULL";
            first.Parameters.Add(SqlHelper.Param("@OrderId", orderId));
            first.Parameters.Add(SqlHelper.Param("@DistributorId", distributorId));
            first.Parameters.Add(SqlHelper.Param("@CustomerId", customerId));
            first.ExecuteNonQuery();
        }
    }
}
