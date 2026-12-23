using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using TradeMall.Common;
using TradeMall.Model;

namespace TradeMall.DAL
{
    /// <summary>
    /// 订单数据访问层（订单主表 + 明细，支持事务）
    /// </summary>
    public class OrderDAL
    {
        private const string OrderColumns = @"Id, OrderNo, CustomerName, Email, Phone, Country, Address,
                                             TotalAmount, SubtotalAmount, DiscountAmount, ShippingFee, ShippingMethod, CouponCode,
                                             CustomerId, ReferrerDistributorId, CommissionRate, CommissionGenerated,
                                             Status, PaymentMethod, Mtcn, SenderName, Notes, CreatedOn, UpdatedOn, CompletedOn";

        /// <summary>
        /// 创建订单（主表 + 明细在同一事务内）
        /// </summary>
        public int Insert(Order order)
        {
            using (SqlConnection conn = new SqlConnection(SqlHelper.ConnectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    string orderSql = @"INSERT INTO dbo.Orders
                        (OrderNo, CustomerName, Email, Phone, Country, Address, TotalAmount,
                         SubtotalAmount, DiscountAmount, ShippingFee, ShippingMethod, CouponCode,
                         CustomerId, ReferrerDistributorId, Status, PaymentMethod, Notes, CreatedOn)
                        VALUES
                        (@OrderNo, @CustomerName, @Email, @Phone, @Country, @Address, @TotalAmount,
                         @SubtotalAmount, @DiscountAmount, @ShippingFee, @ShippingMethod, @CouponCode,
                         @CustomerId, @ReferrerId, @Status, @PaymentMethod, @Notes, GETDATE());
                        SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    SqlCommand cmd = conn.CreateCommand();
                    cmd.Transaction = tran;
                    cmd.CommandText = orderSql;
                    cmd.Parameters.Add(SqlHelper.Param("@OrderNo", order.OrderNo));
                    cmd.Parameters.Add(SqlHelper.Param("@CustomerName", order.CustomerName));
                    cmd.Parameters.Add(SqlHelper.Param("@Email", order.Email));
                    cmd.Parameters.Add(SqlHelper.Param("@Phone", order.Phone));
                    cmd.Parameters.Add(SqlHelper.Param("@Country", order.Country));
                    cmd.Parameters.Add(SqlHelper.Param("@Address", order.Address));
                    cmd.Parameters.Add(SqlHelper.Param("@TotalAmount", order.TotalAmount));
                    cmd.Parameters.Add(SqlHelper.Param("@SubtotalAmount", order.SubtotalAmount));
                    cmd.Parameters.Add(SqlHelper.Param("@DiscountAmount", order.DiscountAmount));
                    cmd.Parameters.Add(SqlHelper.Param("@ShippingFee", order.ShippingFee));
                    cmd.Parameters.Add(SqlHelper.Param("@ShippingMethod", order.ShippingMethod));
                    cmd.Parameters.Add(SqlHelper.Param("@CouponCode", order.CouponCode));
                    cmd.Parameters.Add(SqlHelper.Param("@CustomerId", order.CustomerId));
                    cmd.Parameters.Add(SqlHelper.Param("@ReferrerId", order.ReferrerDistributorId));
                    cmd.Parameters.Add(SqlHelper.Param("@Status", order.Status));
                    cmd.Parameters.Add(SqlHelper.Param("@PaymentMethod", order.PaymentMethod));
                    cmd.Parameters.Add(SqlHelper.Param("@Notes", order.Notes));
                    int orderId = Convert.ToInt32(cmd.ExecuteScalar());

                    foreach (OrderItem item in order.Items)
                    {
                        // 原子扣减库存：WHERE 条件保证不超卖，影响 0 行即回滚
                        SqlCommand stockCmd = conn.CreateCommand();
                        stockCmd.Transaction = tran;
                        stockCmd.CommandText = @"UPDATE dbo.Products
                            SET Stock = Stock - @Qty, SoldCount = SoldCount + @Qty
                            WHERE Id = @ProductId AND IsActive = 1 AND Stock >= @Qty";
                        stockCmd.Parameters.Add(SqlHelper.Param("@Qty", item.Quantity));
                        stockCmd.Parameters.Add(SqlHelper.Param("@ProductId", item.ProductId));
                        if (stockCmd.ExecuteNonQuery() <= 0)
                            throw new InvalidOperationException("商品库存不足或已下架，下单已取消");

                        SqlCommand itemCmd = conn.CreateCommand();
                        itemCmd.Transaction = tran;
                        itemCmd.CommandText = @"INSERT INTO dbo.OrderItems
                            (OrderId, ProductId, ProductName, UnitPrice, Quantity, Subtotal)
                            VALUES (@OrderId, @ProductId, @ProductName, @UnitPrice, @Quantity, @Subtotal)";
                        itemCmd.Parameters.Add(SqlHelper.Param("@OrderId", orderId));
                        itemCmd.Parameters.Add(SqlHelper.Param("@ProductId", item.ProductId));
                        itemCmd.Parameters.Add(SqlHelper.Param("@ProductName", item.ProductName));
                        itemCmd.Parameters.Add(SqlHelper.Param("@UnitPrice", item.UnitPrice));
                        itemCmd.Parameters.Add(SqlHelper.Param("@Quantity", item.Quantity));
                        itemCmd.Parameters.Add(SqlHelper.Param("@Subtotal", item.Subtotal));
                        itemCmd.ExecuteNonQuery();
                    }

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

        public Order GetById(int id)
        {
            return GetOne("SELECT " + OrderColumns + " FROM dbo.Orders WHERE Id = @Id", SqlHelper.Param("@Id", id));
        }

        public Order GetByOrderNo(string orderNo)
        {
            return GetOne("SELECT " + OrderColumns + " FROM dbo.Orders WHERE OrderNo = @OrderNo",
                SqlHelper.Param("@OrderNo", orderNo));
        }

        private Order GetOne(string sql, SqlParameter parameter)
        {
            Order order = null;
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, parameter))
            {
                if (reader.Read()) order = SqlHelper.ToEntity<Order>(reader);
            }
            if (order != null) order.Items = GetItems(order.Id);
            return order;
        }

        public List<OrderItem> GetItems(int orderId)
        {
            string sql = "SELECT * FROM dbo.OrderItems WHERE OrderId = @OrderId ORDER BY Id";
            List<OrderItem> list = new List<OrderItem>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@OrderId", orderId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<OrderItem>(reader));
            }
            return list;
        }

        /// <summary>
        /// 后台订单分页列表
        /// </summary>
        public List<Order> GetPaged(int pageIndex, int pageSize, out int totalCount)
        {
            return GetPaged(pageIndex, pageSize, out totalCount, -1, "");
        }

        /// <summary>后台订单分页：支持状态筛选与订单号/客户/邮箱/汇款单号关键词搜索</summary>
        public List<Order> GetPaged(int pageIndex, int pageSize, out int totalCount, int status, string keyword)
        {
            System.Text.StringBuilder countSql = new System.Text.StringBuilder("SELECT COUNT(*) FROM dbo.Orders WHERE 1=1");
            System.Collections.Generic.List<System.Data.SqlClient.SqlParameter> countParams =
                new System.Collections.Generic.List<System.Data.SqlClient.SqlParameter>();
            AppendOrderFilter(countSql, null, countParams, status, keyword);
            totalCount = Convert.ToInt32(SqlHelper.ExecuteScalar(countSql.ToString(), countParams.ToArray()));

            System.Text.StringBuilder listSql = new System.Text.StringBuilder();
            listSql.Append(@"SELECT * FROM (SELECT ").Append(OrderColumns)
                   .Append(@", ROW_NUMBER() OVER (ORDER BY CreatedOn DESC) AS RowNum FROM dbo.Orders WHERE 1=1");
            System.Collections.Generic.List<System.Data.SqlClient.SqlParameter> listParams =
                new System.Collections.Generic.List<System.Data.SqlClient.SqlParameter>();
            AppendOrderFilter(null, listSql, listParams, status, keyword);

            int start = (pageIndex - 1) * pageSize + 1;
            int end = pageIndex * pageSize;
            listSql.Append(") AS Paged WHERE RowNum BETWEEN @Start AND @End ORDER BY RowNum");
            listParams.Add(SqlHelper.Param("@Start", start));
            listParams.Add(SqlHelper.Param("@End", end));
            List<Order> list = new List<Order>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(listSql.ToString(), listParams.ToArray()))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Order>(reader));
            }
            return list;
        }

        /// <summary>导出对账用：按同一筛选条件取全部订单</summary>
        public List<Order> GetForExport(int status, string keyword)
        {
            System.Text.StringBuilder sql = new System.Text.StringBuilder();
            sql.Append("SELECT ").Append(OrderColumns).Append(" FROM dbo.Orders WHERE 1=1");
            System.Collections.Generic.List<System.Data.SqlClient.SqlParameter> ps =
                new System.Collections.Generic.List<System.Data.SqlClient.SqlParameter>();
            AppendOrderFilter(null, sql, ps, status, keyword);
            sql.Append(" ORDER BY CreatedOn DESC");
            List<Order> list = new List<Order>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql.ToString(), ps.ToArray()))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Order>(reader));
            }
            return list;
        }

        private static void AppendOrderFilter(System.Text.StringBuilder countSql, System.Text.StringBuilder listSql,
            System.Collections.Generic.List<System.Data.SqlClient.SqlParameter> ps, int status, string keyword)
        {
            if (status >= 0 && status <= 5)
            {
                string frag = " AND Status = @Status";
                if (countSql != null) countSql.Append(frag);
                if (listSql != null) listSql.Append(frag);
                ps.Add(SqlHelper.Param("@Status", status));
            }
            keyword = (keyword ?? "").Trim();
            if (keyword.Length > 0)
            {
                if (keyword.Length > 100) keyword = keyword.Substring(0, 100);
                string frag = @" AND (OrderNo LIKE @Kw OR CustomerName LIKE @Kw OR Email LIKE @Kw
                                    OR ISNULL(Mtcn, '') LIKE @Kw OR ISNULL(SenderName, '') LIKE @Kw)";
                if (countSql != null) countSql.Append(frag);
                if (listSql != null) listSql.Append(frag);
                ps.Add(SqlHelper.Param("@Kw", "%" + keyword.Replace("[", "[[").Replace("]", "]]") + "%"));
            }
        }

        /// <summary>按客户 Id 查询其全部订单（个人中心用）</summary>
        public List<Order> GetByCustomer(int customerId)
        {
            string sql = "SELECT " + OrderColumns + " FROM dbo.Orders WHERE CustomerId = @CustomerId ORDER BY CreatedOn DESC";
            List<Order> list = new List<Order>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@CustomerId", customerId)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Order>(reader));
            }
            return list;
        }

        /// <summary>按邮箱查询订单（兼容游客下单按邮箱归集）</summary>
        public List<Order> GetByEmail(string email)
        {
            string sql = "SELECT " + OrderColumns + " FROM dbo.Orders WHERE Email = @Email ORDER BY CreatedOn DESC";
            List<Order> list = new List<Order>();
            using (SqlDataReader reader = SqlHelper.ExecuteReader(sql, SqlHelper.Param("@Email", email)))
            {
                while (reader.Read()) list.Add(SqlHelper.ToEntity<Order>(reader));
            }
            return list;
        }

        /// <summary>订单统计：总订单数、有效销售额（剔除已取消）、待付款订单数（仪表盘用）</summary>
        public void GetOrderStats(out int totalOrders, out decimal totalSales, out int pendingOrders)
        {
            object result = SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.Orders");
            totalOrders = result == null ? 0 : Convert.ToInt32(result);
            result = SqlHelper.ExecuteScalar("SELECT ISNULL(SUM(TotalAmount), 0) FROM dbo.Orders WHERE Status <> @Cancelled",
                SqlHelper.Param("@Cancelled", (int)OrderStatus.Cancelled));
            totalSales = result == null ? 0 : Convert.ToDecimal(result);
            result = SqlHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.Orders WHERE Status IN (@Pending, @Mtcn)",
                SqlHelper.Param("@Pending", (int)OrderStatus.PendingPayment),
                SqlHelper.Param("@Mtcn", (int)OrderStatus.MtcnSubmitted));
            pendingOrders = result == null ? 0 : Convert.ToInt32(result);
        }

        /// <summary>判断客户是否真实购买过指定商品（已达确认收款及以上的有效订单）</summary>
        public bool HasPurchasedProduct(int customerId, string email, int productId)
        {
            string sql = @"SELECT COUNT(*) FROM dbo.OrderItems i
                           INNER JOIN dbo.Orders o ON o.Id = i.OrderId
                           WHERE i.ProductId = @ProductId
                             AND o.Status IN (@Verified, @Shipped, @Completed)
                             AND ((@CustomerId > 0 AND o.CustomerId = @CustomerId)
                                  OR (@Email <> '' AND o.Email = @Email))";
            object result = SqlHelper.ExecuteScalar(sql,
                SqlHelper.Param("@ProductId", productId),
                SqlHelper.Param("@Verified", (int)OrderStatus.PaymentVerified),
                SqlHelper.Param("@Shipped", (int)OrderStatus.Shipped),
                SqlHelper.Param("@Completed", (int)OrderStatus.Completed),
                SqlHelper.Param("@CustomerId", customerId),
                SqlHelper.Param("@Email", email ?? string.Empty));
            return result != null && Convert.ToInt32(result) > 0;
        }

        /// <summary>条件更新订单状态：仅当当前状态等于预期状态时生效，防止并发与越级流转</summary>
        public bool UpdateStatusIfCurrent(int orderId, int expectedStatus, int newStatus)
        {
            // 进入"已完成"时记录完成时间，作为佣金到账等待期（默认 10 天）的起点
            string sql = newStatus == (int)OrderStatus.Completed
                ? "UPDATE dbo.Orders SET Status = @NewStatus, UpdatedOn = GETDATE(), CompletedOn = GETDATE() WHERE Id = @Id AND Status = @Expected"
                : "UPDATE dbo.Orders SET Status = @NewStatus, UpdatedOn = GETDATE() WHERE Id = @Id AND Status = @Expected";
            return SqlHelper.ExecuteNonQuery(
                sql,
                SqlHelper.Param("@Id", orderId),
                SqlHelper.Param("@Expected", expectedStatus),
                SqlHelper.Param("@NewStatus", newStatus)) > 0;
        }

        /// <summary>订单进入已完成时，为该订单尚未到账的佣金写入预计到账时间 = 完成时间 + 等待天数</summary>
        public void SetCommissionAvailableOn(int orderId, int holdDays)
        {
            SqlHelper.ExecuteNonQuery(
                @"UPDATE cr SET AvailableOn = DATEADD(DAY, @HoldDays, o.CompletedOn)
                  FROM dbo.CommissionRecords cr JOIN dbo.Orders o ON o.Id = cr.OrderId
                  WHERE cr.OrderId = @OrderId AND cr.Status = 0 AND o.Status = 4 AND o.CompletedOn IS NOT NULL",
                SqlHelper.Param("@OrderId", orderId),
                SqlHelper.Param("@HoldDays", holdDays));
        }

        /// <summary>
        /// 提交西联汇款 MTCN：更新订单状态并写入汇款记录（事务）。
        /// 规范化 MTCN 并全局查重，防止同一汇款单号被重复使用；订单状态与已核验状态也做校验。
        /// </summary>
        public void SubmitMtcn(int orderId, string mtcn, string senderName, decimal? amount, DateTime? sentDate)
        {
            string normalizedMtcn = (mtcn ?? string.Empty).Trim().ToUpperInvariant();
            if (normalizedMtcn.Length < 6)
                throw new ArgumentException("MTCN 汇款监控号至少 6 位");
            if (!System.Text.RegularExpressions.Regex.IsMatch(normalizedMtcn, @"^[A-Z0-9\-]+$"))
                throw new ArgumentException("MTCN 只能包含数字、字母与连字符");

            using (SqlConnection conn = new SqlConnection(SqlHelper.ConnectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    // 校验订单存在且处于待付款状态
                    SqlCommand checkOrder = conn.CreateCommand();
                    checkOrder.Transaction = tran;
                    checkOrder.CommandText = "SELECT Status FROM dbo.Orders WHERE Id = @Id";
                    checkOrder.Parameters.Add(SqlHelper.Param("@Id", orderId));
                    object statusObj = checkOrder.ExecuteScalar();
                    if (statusObj == null) throw new InvalidOperationException("订单不存在");
                    int currentStatus = Convert.ToInt32(statusObj);
                    if (currentStatus >= (int)OrderStatus.PaymentVerified)
                        throw new InvalidOperationException("该订单已确认收款，无需重复提交 MTCN");

                    // 全局查重：同一 MTCN 不得被任何订单（含本订单）重复使用
                    SqlCommand checkMtcn = conn.CreateCommand();
                    checkMtcn.Transaction = tran;
                    checkMtcn.CommandText = "SELECT COUNT(*) FROM dbo.PaymentRecords WHERE Mtcn = @Mtcn";
                    checkMtcn.Parameters.Add(SqlHelper.Param("@Mtcn", normalizedMtcn));
                    if (Convert.ToInt32(checkMtcn.ExecuteScalar()) > 0)
                        throw new InvalidOperationException("该 MTCN 已被使用，请核对汇款监控号");

                    SqlCommand update = conn.CreateCommand();
                    update.Transaction = tran;
                    update.CommandText = @"UPDATE dbo.Orders SET Status = @Status, Mtcn = @Mtcn,
                                           SenderName = @SenderName, UpdatedOn = GETDATE() WHERE Id = @Id";
                    update.Parameters.Add(SqlHelper.Param("@Status", (int)OrderStatus.MtcnSubmitted));
                    update.Parameters.Add(SqlHelper.Param("@Mtcn", normalizedMtcn));
                    update.Parameters.Add(SqlHelper.Param("@SenderName", senderName));
                    update.Parameters.Add(SqlHelper.Param("@Id", orderId));
                    update.ExecuteNonQuery();

                    SqlCommand insert = conn.CreateCommand();
                    insert.Transaction = tran;
                    insert.CommandText = @"INSERT INTO dbo.PaymentRecords
                        (OrderId, Mtcn, SenderName, Amount, SentDate, IsVerified, CreatedOn)
                        VALUES (@OrderId, @Mtcn, @SenderName, @Amount, @SentDate, 0, GETDATE())";
                    insert.Parameters.Add(SqlHelper.Param("@OrderId", orderId));
                    insert.Parameters.Add(SqlHelper.Param("@Mtcn", normalizedMtcn));
                    insert.Parameters.Add(SqlHelper.Param("@SenderName", senderName));
                    insert.Parameters.Add(SqlHelper.Param("@Amount", amount));
                    insert.Parameters.Add(SqlHelper.Param("@SentDate", sentDate));
                    insert.ExecuteNonQuery();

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
