using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 佣金数据访问层：成单后生成佣金（事务 + 幂等）与查询结算
    /// </summary>
    public class CommissionDAL
    {
        private const string SelectSql = @"SELECT cr.*, o.OrderNo, d.Code AS DistributorCode, c.Name AS CustomerName
                                           FROM dbo.CommissionRecords cr
                                           LEFT JOIN dbo.Orders o ON o.Id = cr.OrderId
                                           LEFT JOIN dbo.Distributors d ON d.Id = cr.DistributorId
                                           LEFT JOIN dbo.Customers c ON c.Id = cr.CustomerId";

        public CommissionRecord GetById(int id)
        {
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                SelectSql + " WHERE cr.Id = @Id", SqlHelper.Param("@Id", id)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<CommissionRecord>(reader);
            }
            return null;
        }

        public List<CommissionRecord> GetByDistributor(int distributorId)
        {
            List<CommissionRecord> list = new List<CommissionRecord>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                SelectSql + " WHERE cr.DistributorId = @Id ORDER BY cr.GeneratedOn DESC",
                SqlHelper.Param("@Id", distributorId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<CommissionRecord>(reader));
            }
            return list;
        }

        public List<CommissionRecord> GetPaged(int pageIndex, int pageSize, out int totalCount, int statusFilter)
        {
            string where = statusFilter >= 0 ? "WHERE cr.Status = @Status" : string.Empty;
            totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.CommissionRecords cr " + where,
                statusFilter >= 0 ? SqlHelper.Param("@Status", statusFilter) : null));

            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT cr.*, o.OrderNo, d.Code AS DistributorCode, c.Name AS CustomerName,
                                     ROW_NUMBER() OVER (ORDER BY cr.GeneratedOn DESC) AS RowNum
                              " + SelectSql.Substring(SelectSql.IndexOf("FROM")) + " " + where + @"
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";

            List<SqlParameter> parameters = new List<SqlParameter>();
            if (statusFilter >= 0) parameters.Add(SqlHelper.Param("@Status", statusFilter));
            parameters.Add(SqlHelper.Param("@Start", start));
            parameters.Add(SqlHelper.Param("@End", end));

            List<CommissionRecord> list = new List<CommissionRecord>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, parameters.ToArray()))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<CommissionRecord>(reader));
            }
            return list;
        }

        /// <summary>
        /// 订单成单后生成佣金。事务内完成，OrderId 唯一约束保证幂等。
        /// 返回生成的佣金金额；不需要生成时返回 0。
        /// </summary>
        public decimal GenerateForOrder(int orderId, int commissionStatus)
        {
            using (SqlConnection conn = new SqlConnection(SqlHelper.ConnectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    // 1. 读取订单快照
                    int? distributorId = null;
                    int? customerId = null;
                    decimal orderAmount = 0;
                    bool generated = false;
                    int orderStatus = -1;

                    SqlCommand readOrder = conn.CreateCommand();
                    readOrder.Transaction = tran;
                    readOrder.CommandText = @"SELECT ReferrerDistributorId, CustomerId, TotalAmount,
                                              CommissionGenerated, Status FROM dbo.Orders WHERE Id = @Id";
                    readOrder.Parameters.Add(SqlHelper.Param("@Id", orderId));
                    using (SqlDataReader reader = readOrder.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            if (!reader.IsDBNull(0)) distributorId = reader.GetInt32(0);
                            if (!reader.IsDBNull(1)) customerId = reader.GetInt32(1);
                            orderAmount = reader.GetDecimal(2);
                            generated = reader.GetBoolean(3);
                            orderStatus = reader.GetInt32(4);
                        }
                    }
                    if (!distributorId.HasValue || generated || orderStatus < commissionStatus)
                    {
                        tran.Rollback();
                        return 0;
                    }

                    // 2. 分销商必须处于正常状态
                    SqlCommand readDist = conn.CreateCommand();
                    readDist.Transaction = tran;
                    readDist.CommandText = "SELECT Status, LevelId FROM dbo.Distributors WHERE Id = @Id";
                    readDist.Parameters.Add(SqlHelper.Param("@Id", distributorId.Value));
                    int distStatus = -1, levelId = 0;
                    using (SqlDataReader reader = readDist.ExecuteReader())
                    {
                        if (reader.Read()) { distStatus = reader.GetInt32(0); levelId = reader.GetInt32(1); }
                    }
                    if (distStatus != (int)DistributorStatus.Approved)
                    {
                        tran.Rollback();
                        return 0;
                    }

                    // 3. 取订单首个产品的分类，用于分类规则匹配
                    int productId = 0, categoryId = 0;
                    SqlCommand readProduct = conn.CreateCommand();
                    readProduct.Transaction = tran;
                    readProduct.CommandText = @"SELECT TOP 1 i.ProductId, p.CategoryId
                                                FROM dbo.OrderItems i JOIN dbo.Products p ON p.Id = i.ProductId
                                                WHERE i.OrderId = @OrderId";
                    readProduct.Parameters.Add(SqlHelper.Param("@OrderId", orderId));
                    using (SqlDataReader reader = readProduct.ExecuteReader())
                    {
                        if (reader.Read()) { productId = reader.GetInt32(0); categoryId = reader.GetInt32(1); }
                    }

                    // 4. 匹配规则：专属 > 产品 > 分类 > 全局，未命中则用等级比例，再回退系统默认
                    CommissionRule rule = new CommissionRuleDAL().Match(distributorId.Value, categoryId, productId);
                    int commissionType;
                    decimal commissionValue;
                    decimal? maxCommission;
                    int? ruleId;

                    if (rule != null)
                    {
                        commissionType = rule.CommissionType;
                        commissionValue = rule.CommissionValue;
                        maxCommission = rule.MaxCommission;
                        ruleId = rule.Id;
                    }
                    else
                    {
                        SettingDAL settings = new SettingDAL();
                        decimal levelRate = settings.GetDecimal("Level" + levelId + "Rate", -1);
                        if (levelRate < 0)
                        {
                            SqlCommand rateCmd = conn.CreateCommand();
                            rateCmd.Transaction = tran;
                            rateCmd.CommandText = "SELECT CommissionRate FROM dbo.DistributorLevels WHERE Id = @Id";
                            rateCmd.Parameters.Add(SqlHelper.Param("@Id", levelId));
                            object rateValue = rateCmd.ExecuteScalar();
                            levelRate = rateValue == null
                                ? settings.GetDecimal("DefaultCommissionRate", 0.05m)
                                : Convert.ToDecimal(rateValue);
                        }
                        commissionType = (int)CommissionType.Percentage;
                        commissionValue = levelRate;
                        maxCommission = null;
                        ruleId = null;
                    }

                    decimal commission = commissionType == (int)CommissionType.FixedAmount
                        ? commissionValue
                        : decimal.Round(orderAmount * commissionValue, 2);
                    if (maxCommission.HasValue && commission > maxCommission.Value) commission = maxCommission.Value;
                    commission = decimal.Round(commission, 2);

                    // 5. 写入佣金记录（OrderId 唯一，若并发重复会抛异常并回滚）
                    SqlCommand insert = conn.CreateCommand();
                    insert.Transaction = tran;
                    insert.CommandText = @"INSERT INTO dbo.CommissionRecords
                        (OrderId, DistributorId, CustomerId, OrderAmount, RuleId, CommissionType,
                         CommissionRate, CommissionAmount, Status, Remark, GeneratedOn, ConfirmedOn)
                        VALUES (@OrderId, @DistributorId, @CustomerId, @Amount, @RuleId, @Type,
                                @Rate, @Commission, @Status, @Remark, GETDATE(), GETDATE())";
                    insert.Parameters.Add(SqlHelper.Param("@OrderId", orderId));
                    insert.Parameters.Add(SqlHelper.Param("@DistributorId", distributorId.Value));
                    insert.Parameters.Add(SqlHelper.Param("@CustomerId", customerId));
                    insert.Parameters.Add(SqlHelper.Param("@Amount", orderAmount));
                    insert.Parameters.Add(SqlHelper.Param("@RuleId", ruleId));
                    insert.Parameters.Add(SqlHelper.Param("@Type", commissionType));
                    insert.Parameters.Add(SqlHelper.Param("@Rate", commissionType == (int)CommissionType.Percentage ? (object)commissionValue : null));
                    insert.Parameters.Add(SqlHelper.Param("@Commission", commission));
                    insert.Parameters.Add(SqlHelper.Param("@Status", (int)CommissionStatus.Available));
                    insert.Parameters.Add(SqlHelper.Param("@Remark", rule == null ? "按等级/默认比例" : "规则：" + rule.Name));
                    insert.ExecuteNonQuery();

                    // 6. 标记订单已生成佣金
                    SqlCommand markOrder = conn.CreateCommand();
                    markOrder.Transaction = tran;
                    markOrder.CommandText = @"UPDATE dbo.Orders SET CommissionGenerated = 1, CommissionRate = @Rate WHERE Id = @Id";
                    markOrder.Parameters.Add(SqlHelper.Param("@Rate", commissionType == (int)CommissionType.Percentage ? (object)commissionValue : null));
                    markOrder.Parameters.Add(SqlHelper.Param("@Id", orderId));
                    markOrder.ExecuteNonQuery();

                    // 7. 累计分销商佣金与业绩（含自动升级）
                    SqlCommand addCommission = conn.CreateCommand();
                    addCommission.Transaction = tran;
                    addCommission.CommandText = @"UPDATE dbo.Distributors SET TotalCommission = TotalCommission + @Commission WHERE Id = @Id";
                    addCommission.Parameters.Add(SqlHelper.Param("@Commission", commission));
                    addCommission.Parameters.Add(SqlHelper.Param("@Id", distributorId.Value));
                    addCommission.ExecuteNonQuery();
                    new DistributorDAL().AddSales(conn, tran, distributorId.Value, orderAmount);

                    // 8. 累计推荐关系业绩
                    if (customerId.HasValue)
                    {
                        new ReferralDAL().AddSales(conn, tran, distributorId.Value, customerId.Value, orderId, orderAmount, commission);
                    }

                    tran.Commit();
                    return commission;
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
        }

        /// <summary>
        /// 订单取消/退款时作废佣金并扣回未结算金额（已结算的不扣）
        /// </summary>
        public void VoidForOrder(int orderId, string reason)
        {
            using (SqlConnection conn = new SqlConnection(SqlHelper.ConnectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    SqlCommand read = conn.CreateCommand();
                    read.Transaction = tran;
                    read.CommandText = @"SELECT DistributorId, CommissionAmount, Status FROM dbo.CommissionRecords WHERE OrderId = @Id";
                    read.Parameters.Add(SqlHelper.Param("@Id", orderId));
                    int distributorId = 0;
                    decimal amount = 0;
                    int status = -1;
                    using (SqlDataReader reader = read.ExecuteReader())
                    {
                        if (reader.Read()) { distributorId = reader.GetInt32(0); amount = reader.GetDecimal(1); status = reader.GetInt32(2); }
                    }
                    if (status >= 0 && status != (int)CommissionStatus.Void)
                    {
                        SqlCommand upd = conn.CreateCommand();
                        upd.Transaction = tran;
                        upd.CommandText = @"UPDATE dbo.CommissionRecords SET Status = 2, Remark = @Reason WHERE OrderId = @Id";
                        upd.Parameters.Add(SqlHelper.Param("@Reason", reason));
                        upd.Parameters.Add(SqlHelper.Param("@Id", orderId));
                        upd.ExecuteNonQuery();

                        if (status == (int)CommissionStatus.Available)
                        {
                            SqlCommand deduct = conn.CreateCommand();
                            deduct.Transaction = tran;
                            deduct.CommandText = @"UPDATE dbo.Distributors SET TotalCommission = TotalCommission - @Amount WHERE Id = @Id";
                            deduct.Parameters.Add(SqlHelper.Param("@Amount", amount));
                            deduct.Parameters.Add(SqlHelper.Param("@Id", distributorId));
                            deduct.ExecuteNonQuery();
                        }
                    }
                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
        }

        /// <summary>佣金统计：累计可用佣金、累计已结算佣金、佣金记录数（仪表盘用）</summary>
        public void GetStats(out decimal available, out decimal settled, out int count)
        {
            object result = SqlHelper.ExecuteScalar(
                "SELECT ISNULL(SUM(CommissionAmount), 0) FROM dbo.CommissionRecords WHERE Status = @Status",
                SqlHelper.Param("@Status", (int)CommissionStatus.Available));
            available = result == null ? 0 : Convert.ToDecimal(result);
            result = SqlHelper.ExecuteScalar(
                "SELECT ISNULL(SUM(CommissionAmount), 0) FROM dbo.CommissionRecords WHERE Status = @Status",
                SqlHelper.Param("@Status", (int)CommissionStatus.Settled));
            settled = result == null ? 0 : Convert.ToDecimal(result);
            result = SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.CommissionRecords");
            count = result == null ? 0 : Convert.ToInt32(result);
        }

        /// <summary>
        /// 提现审核通过时，将待提现佣金标记为已结算（事务内调用）
        /// </summary>
        public void MarkSettled(SqlConnection conn, SqlTransaction tran, int distributorId, decimal amount, DateTime settledOn)
        {
            SqlCommand cmd = conn.CreateCommand();
            cmd.Transaction = tran;
            cmd.CommandText = @"UPDATE dbo.CommissionRecords
                                SET Status = 3, SettledOn = @SettledOn
                                WHERE Id IN (
                                    SELECT t.Id FROM (
                                        SELECT c.Id,
                                               (SELECT SUM(c2.CommissionAmount)
                                                FROM dbo.CommissionRecords c2
                                                WHERE c2.DistributorId = @DistributorId AND c2.Status = 1
                                                  AND (c2.GeneratedOn < c.GeneratedOn OR (c2.GeneratedOn = c.GeneratedOn AND c2.Id <= c.Id))
                                               ) AS RunningTotal
                                        FROM dbo.CommissionRecords c
                                        WHERE c.DistributorId = @DistributorId AND c.Status = 1
                                    ) t WHERE t.RunningTotal <= @Amount
                                )";
            cmd.Parameters.Add(SqlHelper.Param("@SettledOn", settledOn));
            cmd.Parameters.Add(SqlHelper.Param("@DistributorId", distributorId));
            cmd.Parameters.Add(SqlHelper.Param("@Amount", amount));
            cmd.ExecuteNonQuery();
        }
    }
}
