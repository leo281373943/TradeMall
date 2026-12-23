using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>会员模块数据访问层：等级、积分流水、收货地址、后台会员列表</summary>
    public class MemberDAL
    {
        /* -------------------- 会员等级 -------------------- */
        public List<MemberLevel> GetLevels(bool activeOnly)
        {
            List<MemberLevel> list = new List<MemberLevel>();
            string sql = "SELECT * FROM dbo.MemberLevels";
            if (activeOnly) sql += " WHERE IsActive = 1";
            sql += " ORDER BY SortOrder, MinSpent";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<MemberLevel>(reader));
            }
            return list;
        }

        public MemberLevel GetLevel(int id)
        {
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.MemberLevels WHERE Id = @Id", SqlHelper.Param("@Id", id)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<MemberLevel>(reader);
            }
            return null;
        }

        /// <summary>按累计消费额匹配会员等级（取达标且排序最靠前的等级）</summary>
        public MemberLevel GetLevelBySpent(decimal spent)
        {
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                @"SELECT TOP 1 * FROM dbo.MemberLevels
                  WHERE IsActive = 1 AND MinSpent <= @Spent
                  ORDER BY MinSpent DESC, SortOrder DESC",
                SqlHelper.Param("@Spent", spent)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<MemberLevel>(reader);
            }
            return GetLevel(1);
        }

        public void SaveLevel(MemberLevel level)
        {
            if (level == null) throw new ArgumentNullException("level");
            if (string.IsNullOrEmpty(level.Name)) throw new ArgumentException("请填写等级名称");
            if (level.Id > 0)
            {
                SqlHelper.ExecuteNonQuery(
                    @"UPDATE dbo.MemberLevels SET Name=@Name, MinSpent=@MinSpent, DiscountRate=@DiscountRate,
                      PointsRate=@PointsRate, SortOrder=@SortOrder, Description=@Description, IsActive=@IsActive
                      WHERE Id=@Id",
                    SqlHelper.Param("@Id", level.Id),
                    SqlHelper.Param("@Name", level.Name),
                    SqlHelper.Param("@MinSpent", level.MinSpent),
                    SqlHelper.Param("@DiscountRate", level.DiscountRate),
                    SqlHelper.Param("@PointsRate", level.PointsRate),
                    SqlHelper.Param("@SortOrder", level.SortOrder),
                    SqlHelper.Param("@Description", level.Description),
                    SqlHelper.Param("@IsActive", level.IsActive));
            }
            else
            {
                SqlHelper.ExecuteNonQuery(
                    @"INSERT INTO dbo.MemberLevels (Name, MinSpent, DiscountRate, PointsRate, SortOrder, Description, IsActive)
                      VALUES (@Name, @MinSpent, @DiscountRate, @PointsRate, @SortOrder, @Description, @IsActive)",
                    SqlHelper.Param("@Name", level.Name),
                    SqlHelper.Param("@MinSpent", level.MinSpent),
                    SqlHelper.Param("@DiscountRate", level.DiscountRate),
                    SqlHelper.Param("@PointsRate", level.PointsRate),
                    SqlHelper.Param("@SortOrder", level.SortOrder),
                    SqlHelper.Param("@Description", level.Description),
                    SqlHelper.Param("@IsActive", level.IsActive));
            }
        }

        /* -------------------- 积分流水 -------------------- */
        public List<MemberPoint> GetPoints(int customerId, int pageIndex, int pageSize, out int totalCount)
        {
            return GetPoints(customerId, pageIndex, pageSize, out totalCount, 0);
        }

        /// <summary>分页查询积分明细，typeFilter &gt; 0 时按流水类型筛选</summary>
        public List<MemberPoint> GetPoints(int customerId, int pageIndex, int pageSize, out int totalCount, int typeFilter)
        {
            List<MemberPoint> list = new List<MemberPoint>();
            string filter = typeFilter > 0 ? " AND Type = @Type" : "";
            string countSql = "SELECT COUNT(*) FROM dbo.MemberPoints WHERE CustomerId = @Id" + filter;
            if (pageIndex < 1) pageIndex = 1;
            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT *, ROW_NUMBER() OVER (ORDER BY Id DESC) AS RowNum
                              FROM dbo.MemberPoints WHERE CustomerId = @Id" + filter + @"
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";
            if (typeFilter > 0)
            {
                totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(countSql,
                    SqlHelper.Param("@Id", customerId), SqlHelper.Param("@Type", typeFilter)));
                using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                    SqlHelper.Param("@Id", customerId), SqlHelper.Param("@Type", typeFilter),
                    SqlHelper.Param("@Start", start), SqlHelper.Param("@End", end)))
                {
                    while (reader.Read()) list.Add(SqlHelper.ToEntity<MemberPoint>(reader));
                }
            }
            else
            {
                totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(countSql,
                    SqlHelper.Param("@Id", customerId)));
                using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                    SqlHelper.Param("@Id", customerId),
                    SqlHelper.Param("@Start", start), SqlHelper.Param("@End", end)))
                {
                    while (reader.Read()) list.Add(SqlHelper.ToEntity<MemberPoint>(reader));
                }
            }
            return list;
        }

        /// <summary>汇总某会员累计获得、累计消耗积分与流水条数</summary>
        public void GetPointsSummary(int customerId, out int totalEarned, out int totalSpent, out int recordCount)
        {
            totalEarned = 0;
            totalSpent = 0;
            recordCount = 0;
            string sql = @"SELECT
                              ISNULL(SUM(CASE WHEN ChangeAmount > 0 THEN ChangeAmount ELSE 0 END), 0) AS Earned,
                              ISNULL(SUM(CASE WHEN ChangeAmount < 0 THEN -ChangeAmount ELSE 0 END), 0) AS Spent,
                              COUNT(*) AS RecordCount
                           FROM dbo.MemberPoints WHERE CustomerId = @Id";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                SqlHelper.Param("@Id", customerId)))
            {
                if (reader.Read())
                {
                    totalEarned = Convert.ToInt32(reader["Earned"]);
                    totalSpent = Convert.ToInt32(reader["Spent"]);
                    recordCount = Convert.ToInt32(reader["RecordCount"]);
                }
            }
        }

        /// <summary>订单积分幂等判断：同一订单同一类型只允许记账一次</summary>
        public bool HasPointsForOrder(string orderNo, int type)
        {
            if (string.IsNullOrEmpty(orderNo)) return false;
            object result = SqlHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.MemberPoints WHERE RelatedOrderNo = @No AND Type = @Type",
                SqlHelper.Param("@No", orderNo),
                SqlHelper.Param("@Type", type));
            return Convert.ToInt32(result) > 0;
        }

        /// <summary>积分变动（事务内更新余额并写流水），返回变动后余额</summary>
        public int ChangePoints(int customerId, int delta, int type, string orderNo, string remark)
        {
            List<SqlCommand> commands = new List<SqlCommand>();

            // 扣减积分时加余额原子条件，防止并发兑换出现负积分
            string balanceGuard = delta < 0 ? " AND PointsBalance >= @Need" : "";
            string updSql = @"UPDATE dbo.Customers SET PointsBalance = PointsBalance + @Delta
                              WHERE Id = @Id" + balanceGuard + @";
                              IF @@ROWCOUNT = 0 RAISERROR('Points balance is insufficient or customer not found', 16, 1);";
            SqlCommand upd = new SqlCommand(updSql);
            upd.Parameters.Add(SqlHelper.Param("@Delta", delta));
            upd.Parameters.Add(SqlHelper.Param("@Id", customerId));
            if (delta < 0) upd.Parameters.Add(SqlHelper.Param("@Need", -delta));

            SqlCommand ins = new SqlCommand(
                @"INSERT INTO dbo.MemberPoints (CustomerId, ChangeAmount, BalanceAfter, Type, RelatedOrderNo, Remark)
                  VALUES (@CustomerId, @Delta,
                    ISNULL((SELECT PointsBalance FROM dbo.Customers WHERE Id = @CustomerId), 0),
                    @Type, @OrderNo, @Remark)");
            ins.Parameters.Add(SqlHelper.Param("@CustomerId", customerId));
            ins.Parameters.Add(SqlHelper.Param("@Delta", delta));
            ins.Parameters.Add(SqlHelper.Param("@Type", type));
            ins.Parameters.Add(SqlHelper.Param("@OrderNo", orderNo));
            ins.Parameters.Add(SqlHelper.Param("@Remark", remark));

            commands.Add(upd);
            commands.Add(ins);
            SqlHelper.ExecuteTransaction(commands);

            return Convert.ToInt32(SqlHelper.ExecuteScalar(
                "SELECT PointsBalance FROM dbo.Customers WHERE Id = @Id", SqlHelper.Param("@Id", customerId)));
        }

        /// <summary>更新客户累计消费与会员等级</summary>
        public void UpdateSpentAndLevel(int customerId, decimal totalSpent, int levelId)
        {
            SqlHelper.ExecuteNonQuery(
                "UPDATE dbo.Customers SET TotalSpent = @Spent, LevelId = @LevelId WHERE Id = @Id",
                SqlHelper.Param("@Spent", totalSpent),
                SqlHelper.Param("@LevelId", levelId),
                SqlHelper.Param("@Id", customerId));
        }

        /// <summary>按客户 Id 与邮箱汇总有效消费额（排除已取消订单）</summary>
        public decimal GetTotalSpent(int customerId, string email)
        {
            object value = SqlHelper.ExecuteScalar(
                @"SELECT ISNULL(SUM(TotalAmount), 0) FROM dbo.Orders
                  WHERE Status <> @Cancelled AND (CustomerId = @Id OR (@Email <> '' AND Email = @Email))",
                SqlHelper.Param("@Cancelled", (int)OrderStatus.Cancelled),
                SqlHelper.Param("@Id", customerId),
                SqlHelper.Param("@Email", email ?? string.Empty));
            return Convert.ToDecimal(value);
        }

        /// <summary>获取某订单已发放的积分</summary>
        public int GetEarnedPointsForOrder(string orderNo)
        {
            if (string.IsNullOrEmpty(orderNo)) return 0;
            object value = SqlHelper.ExecuteScalar(
                "SELECT ISNULL(SUM(ChangeAmount), 0) FROM dbo.MemberPoints WHERE RelatedOrderNo = @No AND Type = @Type",
                SqlHelper.Param("@No", orderNo),
                SqlHelper.Param("@Type", (int)MemberPointType.OrderEarn));
            return Convert.ToInt32(value);
        }

        /* -------------------- 收货地址簿 -------------------- */
        public List<CustomerAddress> GetAddresses(int customerId)
        {
            List<CustomerAddress> list = new List<CustomerAddress>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                @"SELECT * FROM dbo.CustomerAddresses WHERE CustomerId = @Id
                  ORDER BY IsDefault DESC, Id DESC",
                SqlHelper.Param("@Id", customerId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<CustomerAddress>(reader));
            }
            return list;
        }

        public CustomerAddress GetAddress(int id, int customerId)
        {
            using (SqlDataReader reader = SqlHelper.ExecuteReader(
                "SELECT * FROM dbo.CustomerAddresses WHERE Id = @Id AND CustomerId = @CustomerId",
                SqlHelper.Param("@Id", id), SqlHelper.Param("@CustomerId", customerId)))
            {
                if (reader.Read()) return SqlHelper.ToEntity<CustomerAddress>(reader);
            }
            return null;
        }

        public void SaveAddress(CustomerAddress addr)
        {
            if (addr == null) throw new ArgumentNullException("addr");
            if (string.IsNullOrEmpty(addr.ReceiverName)) throw new ArgumentException("请填写收货人姓名");
            if (string.IsNullOrEmpty(addr.Country)) throw new ArgumentException("请填写国家");
            if (string.IsNullOrEmpty(addr.Address)) throw new ArgumentException("请填写详细地址");

            List<SqlCommand> commands = new List<SqlCommand>();
            if (addr.IsDefault)
            {
                SqlCommand clear = new SqlCommand("UPDATE dbo.CustomerAddresses SET IsDefault = 0 WHERE CustomerId = @Id");
                clear.Parameters.Add(SqlHelper.Param("@Id", addr.CustomerId));
                commands.Add(clear);
            }

            SqlCommand save;
            if (addr.Id > 0)
            {
                save = new SqlCommand(
                    @"UPDATE dbo.CustomerAddresses SET ReceiverName=@ReceiverName, Phone=@Phone, Country=@Country,
                      Address=@Address, City=@City, ZipCode=@ZipCode, IsDefault=@IsDefault
                      WHERE Id=@Id AND CustomerId=@CustomerId");
                save.Parameters.Add(SqlHelper.Param("@Id", addr.Id));
                save.Parameters.Add(SqlHelper.Param("@CustomerId", addr.CustomerId));
            }
            else
            {
                save = new SqlCommand(
                    @"INSERT INTO dbo.CustomerAddresses
                      (CustomerId, ReceiverName, Phone, Country, Address, City, ZipCode, IsDefault)
                      VALUES (@CustomerId, @ReceiverName, @Phone, @Country, @Address, @City, @ZipCode, @IsDefault)");
                save.Parameters.Add(SqlHelper.Param("@CustomerId", addr.CustomerId));
            }
            save.Parameters.Add(SqlHelper.Param("@ReceiverName", addr.ReceiverName));
            save.Parameters.Add(SqlHelper.Param("@Phone", addr.Phone));
            save.Parameters.Add(SqlHelper.Param("@Country", addr.Country));
            save.Parameters.Add(SqlHelper.Param("@Address", addr.Address));
            save.Parameters.Add(SqlHelper.Param("@City", addr.City));
            save.Parameters.Add(SqlHelper.Param("@ZipCode", addr.ZipCode));
            save.Parameters.Add(SqlHelper.Param("@IsDefault", addr.IsDefault));
            commands.Add(save);
            SqlHelper.ExecuteTransaction(commands);
        }

        public void DeleteAddress(int id, int customerId)
        {
            SqlHelper.ExecuteNonQuery(
                "DELETE FROM dbo.CustomerAddresses WHERE Id = @Id AND CustomerId = @CustomerId",
                SqlHelper.Param("@Id", id), SqlHelper.Param("@CustomerId", customerId));
        }

        public void SetDefaultAddress(int id, int customerId)
        {
            List<SqlCommand> commands = new List<SqlCommand>();
            SqlCommand clear = new SqlCommand("UPDATE dbo.CustomerAddresses SET IsDefault = 0 WHERE CustomerId = @Id");
            clear.Parameters.Add(SqlHelper.Param("@Id", customerId));
            SqlCommand set = new SqlCommand("UPDATE dbo.CustomerAddresses SET IsDefault = 1 WHERE Id = @Id AND CustomerId = @CustomerId");
            set.Parameters.Add(SqlHelper.Param("@Id", id));
            set.Parameters.Add(SqlHelper.Param("@CustomerId", customerId));
            commands.Add(clear);
            commands.Add(set);
            SqlHelper.ExecuteTransaction(commands);
        }

        /* -------------------- 后台会员列表 -------------------- */
        public List<MemberListItem> GetMemberList(int pageIndex, int pageSize, out int totalCount)
        {
            return GetMemberList(pageIndex, pageSize, out totalCount, -1);
        }

        /// <summary>virtualFilter: -1 全部，0 仅真实会员，1 仅虚拟会员</summary>
        public List<MemberListItem> GetMemberList(int pageIndex, int pageSize, out int totalCount, int virtualFilter)
        {
            List<MemberListItem> list = new List<MemberListItem>();
            string where = virtualFilter == 0 ? "WHERE IsVirtual = 0" : (virtualFilter == 1 ? "WHERE IsVirtual = 1" : "");
            totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.Customers " + where));
            if (pageIndex < 1) pageIndex = 1;
            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            string sql = @"SELECT * FROM (
                              SELECT c.*, ISNULL(l.Name, N'普通会员') AS LevelName,
                                     (SELECT COUNT(*) FROM dbo.Orders o WHERE o.CustomerId = c.Id) AS OrderCount,
                                     ROW_NUMBER() OVER (ORDER BY c.Id DESC) AS RowNum
                              FROM dbo.Customers c
                              LEFT JOIN dbo.MemberLevels l ON l.Id = c.LevelId
                              " + where + @"
                           ) AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum";
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql,
                SqlHelper.Param("@Start", start), SqlHelper.Param("@End", end)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<MemberListItem>(reader));
            }
            return list;
        }
    }
}
