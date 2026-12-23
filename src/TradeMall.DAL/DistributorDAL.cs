using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 分销商数据访问层
    /// </summary>
    public class DistributorDAL
    {
        /// <summary>读取分销商余额前先激活已满到账期的佣金，保证可用金额实时准确</summary>
        private static void ActivateCommissions()
        {
            new CommissionDAL().ActivateMatured();
        }

        public Distributor GetById(int id)
        {
            ActivateCommissions();
            return GetOne("SELECT * FROM dbo.Distributors WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }

        public Distributor GetByCode(string code)
        {
            ActivateCommissions();
            return GetOne("SELECT * FROM dbo.Distributors WHERE Code = @Code AND Status = 1",
                SqlHelper.Param("@Code", code));
        }

        public Distributor GetByCustomerId(int customerId)
        {
            ActivateCommissions();
            return GetOne("SELECT * FROM dbo.Distributors WHERE CustomerId = @CustomerId",
                SqlHelper.Param("@CustomerId", customerId));
        }

        private Distributor GetOne(string sql, SqlParameter parameter)
        {
            Distributor distributor = null;
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, parameter))
            {
                if (reader.Read()) distributor = SqlHelper.ToEntity<Distributor>(reader);
            }
            if (distributor != null)
            {
                distributor.Customer = new CustomerDAL().GetById(distributor.CustomerId);
                distributor.LevelName = GetLevelName(distributor.LevelId);
                FillBalances(distributor);
            }
            return distributor;
        }

        /// <summary>填充在途提现占用与未可用佣金，供计算可提现金额</summary>
        private static void FillBalances(Distributor distributor)
        {
            distributor.LockedWithdrawal = Convert.ToDecimal(SqlHelper.ExecuteScalar(
                @"SELECT ISNULL(SUM(Amount), 0) FROM dbo.WithdrawalRequests
                  WHERE DistributorId = @Id AND Status IN (0, 3)",
                SqlHelper.Param("@Id", distributor.Id)));
            distributor.UnavailableCommission = Convert.ToDecimal(SqlHelper.ExecuteScalar(
                @"SELECT ISNULL(SUM(CommissionAmount), 0) FROM dbo.CommissionRecords
                  WHERE DistributorId = @Id AND Status = 0",
                SqlHelper.Param("@Id", distributor.Id)));
        }

        private string GetLevelName(int levelId)
        {
            object value = SqlHelper.ExecuteScalar(
                "SELECT Name FROM dbo.DistributorLevels WHERE Id = @Id", SqlHelper.Param("@Id", levelId));
            return value == null ? string.Empty : value.ToString();
        }

        public List<DistributorLevel> GetLevels()
        {
            List<DistributorLevel> list = new List<DistributorLevel>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.DistributorLevels ORDER BY SortOrder"))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<DistributorLevel>(reader));
            }
            return list;
        }

        public List<Distributor> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            ActivateCommissions();
            string where = statusFilter >= 0 ? "WHERE d.Status = @Status" : string.Empty;
            totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.Distributors d " + where,
                statusFilter >= 0 ? SqlHelper.Param("@Status", statusFilter) : null));

            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT d.*, ROW_NUMBER() OVER (ORDER BY d.AppliedOn DESC) AS RowNum
                              FROM dbo.Distributors d " + where + @"
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";

            List<SqlParameter> parameters = new List<SqlParameter>();
            if (statusFilter >= 0) parameters.Add(SqlHelper.Param("@Status", statusFilter));
            parameters.Add(SqlHelper.Param("@Start", start));
            parameters.Add(SqlHelper.Param("@End", end));

            List<Distributor> list = new List<Distributor>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, parameters.ToArray()))
            {
                while (reader.Read())
                {
                    Distributor item = SqlHelper.ToEntity<Distributor>(reader);
                    item.Customer = new CustomerDAL().GetById(item.CustomerId);
                    item.LevelName = GetLevelName(item.LevelId);
                    FillBalances(item);
                    list.Add(item);
                }
            }
            return list;
        }

        /// <summary>
        /// 申请成为分销商，返回推广码。若该客户已有申请记录则直接返回原推广码
        /// </summary>
        public string Apply(int customerId, string code, string note)
        {
            Distributor existing = GetByCustomerId(customerId);
            if (existing != null) return existing.Code;

            string sql = @"INSERT INTO dbo.Distributors (CustomerId, Code, LevelId, Status, Note)
                           VALUES (@CustomerId, @Code, 1, 0, @Note);
                           SELECT @Code;";
            object result = SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@CustomerId", customerId),
                SqlHelper.Param("@Code", code),
                SqlHelper.Param("@Note", note));
            return result == null ? code : result.ToString();
        }

        public void Approve(int distributorId, string admin)
        {
            SqlHelper.ExecuteNonQuery(
                @"UPDATE dbo.Distributors SET Status = 1, ApprovedOn = GETDATE(), ApprovedBy = @Admin
                  WHERE Id = @Id AND Status = 0",
                SqlHelper.Param("@Id", distributorId), SqlHelper.Param("@Admin", admin));
        }

        public void Reject(int distributorId, string admin, string note)
        {
            SqlHelper.ExecuteNonQuery(
                @"UPDATE dbo.Distributors SET Status = 3, ApprovedOn = GETDATE(), ApprovedBy = @Admin, Note = @Note
                  WHERE Id = @Id AND Status = 0",
                SqlHelper.Param("@Id", distributorId),
                SqlHelper.Param("@Admin", admin),
                SqlHelper.Param("@Note", note));
        }

        public void SetStatus(int distributorId, int status)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.Distributors SET Status = @Status WHERE Id = @Id",
                SqlHelper.Param("@Id", distributorId), SqlHelper.Param("@Status", status));
        }

        /// <summary>设置分销商收款 PayPal 账号</summary>
        public void SetPayPalAccount(int distributorId, string paypalAccount)
        {
            SqlHelper.ExecuteNonQuery("UPDATE dbo.Distributors SET PayPalAccount = @Account WHERE Id = @Id",
                SqlHelper.Param("@Id", distributorId), SqlHelper.Param("@Account", paypalAccount));
        }

        /// <summary>
        /// 成单后累加分销商业绩，并按条件自动升级等级（在佣金事务中调用）
        /// </summary>
        public void AddSales(SqlConnection conn, SqlTransaction tran, int distributorId, decimal amount)
        {
            SqlCommand cmd = conn.CreateCommand();
            cmd.Transaction = tran;
            cmd.CommandText = @"UPDATE dbo.Distributors
                                SET TotalSales = TotalSales + @Amount, TotalOrders = TotalOrders + 1
                                WHERE Id = @Id";
            cmd.Parameters.Add(SqlHelper.Param("@Amount", amount));
            cmd.Parameters.Add(SqlHelper.Param("@Id", distributorId));
            cmd.ExecuteNonQuery();

            SqlCommand upgrade = conn.CreateCommand();
            upgrade.Transaction = tran;
            upgrade.CommandText = @"UPDATE dbo.Distributors SET LevelId = @LevelId
                                    WHERE Id = @Id AND LevelId < @LevelId
                                      AND TotalOrders >= @MinOrders AND TotalSales >= @MinSales";
            upgrade.Parameters.Add(SqlHelper.Param("@LevelId", 2));
            upgrade.Parameters.Add(SqlHelper.Param("@Id", distributorId));
            upgrade.Parameters.Add(SqlHelper.Param("@MinOrders", 10));
            upgrade.Parameters.Add(SqlHelper.Param("@MinSales", 1000));
            upgrade.ExecuteNonQuery();

            SqlCommand upgrade3 = conn.CreateCommand();
            upgrade3.Transaction = tran;
            upgrade3.CommandText = @"UPDATE dbo.Distributors SET LevelId = 3
                                     WHERE Id = @Id AND LevelId < 3
                                       AND TotalOrders >= 30 AND TotalSales >= 5000";
            upgrade3.Parameters.Add(SqlHelper.Param("@Id", distributorId));
            upgrade3.ExecuteNonQuery();
        }
    }
}
