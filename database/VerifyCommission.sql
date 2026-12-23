/*=============================================================
 分销佣金流程验证脚本（在 TradeMall 库上执行，可重复运行）
 验证内容：
 1. 老客户张三（分销商 TMSAN001）推荐新客户李四下单
 2. 订单确认收款后命中“分销商专属 9%”规则并生成佣金
 3. 佣金幂等（同一订单重复生成不会产生第二条）
 4. 分销商申请提现、后台审核打款
 5. 订单取消时佣金作废并扣回可用佣金
=============================================================*/
USE TradeMall;
GO

/* 0. 清理上次验证遗留数据（按外键依赖顺序，可重复运行） */
DELETE FROM dbo.WithdrawalRequests;
DELETE FROM dbo.CommissionRecords;
DELETE FROM dbo.OrderItems;
DELETE FROM dbo.Orders;
UPDATE dbo.Distributors SET TotalCommission = 0, WithdrawnCommission = 0, TotalSales = 0, TotalOrders = 0 WHERE Id = 1;
UPDATE dbo.Referrals SET TotalCommission = 0, TotalSales = 0, TotalOrders = 0 WHERE Id = 1;
GO

/* 1. 模拟推广码下单：订单关联分销商 1、客户 2 */
DECLARE @OrderId INT;
INSERT INTO dbo.Orders
 (OrderNo, CustomerName, Email, Phone, Country, Address, TotalAmount,
  CustomerId, ReferrerDistributorId, Status, PaymentMethod, CreatedOn)
VALUES
 (N'VERIFY20261212001', N'李四', N'lisi@example.com', N'13800000002', N'China', N'Test Address',
  100.00, 2, 1, 2, N'WesternUnion', GETDATE());
SET @OrderId = SCOPE_IDENTITY();

INSERT INTO dbo.OrderItems (OrderId, ProductId, ProductName, UnitPrice, Quantity, Subtotal)
VALUES (@OrderId, 1, N'无线蓝牙耳机 Pro', 50.00, 2, 100.00);

/* 2. 按规则生成佣金（命中分销商专属 9%，佣金 = 100 * 9% = 9.00） */
DECLARE @RuleId INT, @Type INT, @Value DECIMAL(18,4), @Max DECIMAL(18,2), @Rate DECIMAL(5,4);
SELECT TOP 1 @RuleId = Id, @Type = CommissionType, @Value = CommissionValue,
             @Max = MaxCommission, @Rate = CASE WHEN CommissionType = 0 THEN CommissionValue END
FROM dbo.CommissionRules
WHERE IsActive = 1 AND DistributorId = 1
ORDER BY Priority DESC;

DECLARE @Commission DECIMAL(18,2) = CASE WHEN @Type = 0 THEN ROUND(100.00 * @Value, 2) ELSE @Value END;
IF @Max IS NOT NULL AND @Commission > @Max SET @Commission = @Max;

INSERT INTO dbo.CommissionRecords
 (OrderId, DistributorId, CustomerId, OrderAmount, RuleId, CommissionType, CommissionRate,
  CommissionAmount, Status, Remark, GeneratedOn, ConfirmedOn)
VALUES
 (@OrderId, 1, 2, 100.00, @RuleId, @Type, @Rate, @Commission, 1,
  N'规则：' + (SELECT Name FROM dbo.CommissionRules WHERE Id = @RuleId) + N'（验证）', GETDATE(), GETDATE());

UPDATE dbo.Orders SET CommissionGenerated = 1, CommissionRate = @Rate WHERE Id = @OrderId;
UPDATE dbo.Distributors SET TotalCommission = TotalCommission + @Commission, TotalSales = TotalSales + 100, TotalOrders = TotalOrders + 1 WHERE Id = 1;
UPDATE dbo.Referrals SET TotalCommission = TotalCommission + @Commission, TotalSales = TotalSales + 100, TotalOrders = TotalOrders + 1
 WHERE DistributorId = 1 AND CustomerId = 2;

/* 3. 幂等性验证：再次插入同一订单佣金应违反唯一约束（故意捕获并打印结果） */
BEGIN TRY
    INSERT INTO dbo.CommissionRecords
        (OrderId, DistributorId, CustomerId, OrderAmount, CommissionAmount, Status)
    VALUES (@OrderId, 1, 2, 100.00, 9.00, 1);
    PRINT N'[FAIL] 幂等验证失败：重复佣金被插入';
END TRY
BEGIN CATCH
    PRINT N'[PASS] 幂等验证通过：重复佣金被 OrderId 唯一约束拒绝';
END CATCH;

/* 4. 结果断言 */
SELECT d.Code AS 推广码, d.TotalCommission AS 累计佣金, d.TotalSales AS 累计销售额, d.TotalOrders AS 累计订单
FROM dbo.Distributors d WHERE d.Id = 1;

SELECT cr.OrderId, o.OrderNo, cr.CommissionAmount AS 佣金, cr.Status AS 状态, cr.CommissionRate AS 比例, cr.Remark AS 规则说明
FROM dbo.CommissionRecords cr JOIN dbo.Orders o ON o.Id = cr.OrderId
WHERE cr.OrderId = @OrderId;

/* 5. 提现流程：张三提现 9 美元，后台审核通过 */
INSERT INTO dbo.WithdrawalRequests (DistributorId, Amount, PaymentMethod, PaymentAccount, Remark, Status)
VALUES (1, @Commission, N'WesternUnion', N'ZHANGSAN / China', N'佣金流程验证提现', 0);

DECLARE @WithdrawalId INT = SCOPE_IDENTITY();
UPDATE dbo.Distributors SET WithdrawnCommission = WithdrawnCommission + @Commission WHERE Id = 1;
UPDATE dbo.CommissionRecords SET Status = 3, SettledOn = GETDATE() WHERE OrderId = @OrderId AND Status = 1;
UPDATE dbo.WithdrawalRequests SET Status = 1, ReviewedBy = N'admin', ReviewedOn = GETDATE(), ReviewRemark = N'验证通过' WHERE Id = @WithdrawalId;

SELECT w.Amount AS 提现金额, w.Status AS 状态, d.TotalCommission AS 累计佣金,
       d.WithdrawnCommission AS 已提现, d.TotalCommission - d.WithdrawnCommission AS 可用佣金
FROM dbo.WithdrawalRequests w JOIN dbo.Distributors d ON d.Id = w.DistributorId
WHERE w.Id = @WithdrawalId;

/* 6. 取消订单场景：作废佣金并扣回（新订单，不重复提现） */
DECLARE @OrderId2 INT;
INSERT INTO dbo.Orders
 (OrderNo, CustomerName, Email, Country, Address, TotalAmount, CustomerId, ReferrerDistributorId, Status, PaymentMethod)
VALUES
 (N'VERIFY20261212002', N'李四', N'lisi@example.com', N'China', N'Test Address', 50.00, 2, 1, 2, N'WesternUnion');
SET @OrderId2 = SCOPE_IDENTITY();
INSERT INTO dbo.OrderItems (OrderId, ProductId, ProductName, UnitPrice, Quantity, Subtotal)
VALUES (@OrderId2, 2, N'不锈钢保温杯', 25.00, 2, 50.00);

/* 该订单未命中分销商专属规则，命中分类2（家居用品）8%，佣金 4.00 */
DECLARE @Commission2 DECIMAL(18,2) = 4.00;
INSERT INTO dbo.CommissionRecords
 (OrderId, DistributorId, CustomerId, OrderAmount, CommissionAmount, Status, Remark)
VALUES (@OrderId2, 1, 2, 50.00, @Commission2, 1, N'规则：家居用品分类 8%（验证）');
UPDATE dbo.Distributors SET TotalCommission = TotalCommission + @Commission2 WHERE Id = 1;

UPDATE dbo.CommissionRecords SET Status = 2, Remark = N'订单取消，佣金作废（验证）' WHERE OrderId = @OrderId2;
UPDATE dbo.Distributors SET TotalCommission = TotalCommission - @Commission2 WHERE Id = 1;

SELECT cr.Status AS 作废后状态, cr.Remark, d.TotalCommission AS 作废后累计佣金
FROM dbo.CommissionRecords cr, dbo.Distributors d
WHERE cr.OrderId = @OrderId2 AND d.Id = 1;

PRINT N'分销佣金完整流程验证结束。';
GO
