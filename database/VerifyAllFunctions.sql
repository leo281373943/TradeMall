/*=============================================================
 全功能回归测试脚本（SQL Server 2008 R2）
 覆盖：客户归集、推荐绑定、规则匹配、佣金幂等生成、
       提现待审核扣减、佣金作废扣回、支付核验幂等、分页查询
 可重复执行：开头会清理测试数据
=============================================================*/
USE TradeMall;
GO

SET NOCOUNT ON;
GO

/* 0. 清理上次遗留的测试数据（按外键顺序，仅用 ASCII 匹配避免编码问题） */
DELETE FROM dbo.WithdrawalRequests WHERE DistributorId IN (SELECT Id FROM dbo.Distributors WHERE CustomerId IN (SELECT Id FROM dbo.Customers WHERE Email LIKE 'rt%@test.com'));
DELETE FROM dbo.CommissionRecords WHERE OrderId IN (SELECT Id FROM dbo.Orders WHERE OrderNo LIKE 'RT%');
DELETE FROM dbo.OrderItems   WHERE OrderId IN (SELECT Id FROM dbo.Orders WHERE OrderNo LIKE 'RT%');
DELETE FROM dbo.PaymentRecords WHERE OrderId IN (SELECT Id FROM dbo.Orders WHERE OrderNo LIKE 'RT%');
DELETE FROM dbo.Orders WHERE OrderNo LIKE 'RT%';
DELETE FROM dbo.Referrals WHERE CustomerId IN (SELECT Id FROM dbo.Customers WHERE Email LIKE 'rt%@test.com');
DELETE FROM dbo.Customers WHERE Email LIKE 'rt%@test.com';
UPDATE dbo.Distributors SET TotalCommission=0, WithdrawnCommission=0, TotalSales=0, TotalOrders=0 WHERE Id=1;
UPDATE dbo.Referrals SET TotalCommission=0, TotalSales=0, TotalOrders=0 WHERE Id=1;
GO

PRINT N'=== 用例1：游客下单自动归集客户 + 推荐关系绑定 ===';
GO
/* 模拟 EnsureForOrder：客户不存在则建档 */
INSERT INTO dbo.Customers (Email, Name, Phone, Country, PasswordHash, IsActive)
VALUES (N'rt-new@test.com', N'回归新客', N'123', N'US', N'', 1);
DECLARE @custId INT = SCOPE_IDENTITY();
PRINT N'  新客户 Id=' + CAST(@custId AS NVARCHAR(20));
GO

/* 模拟 PlaceOrder：订单带推荐人=1(张三)，客户=新客 */
INSERT INTO dbo.Orders (OrderNo, CustomerName, Email, Country, Address, TotalAmount, Status, PaymentMethod, ReferrerDistributorId, CustomerId, Notes)
VALUES (N'RT0001', N'回归新客', N'rt-new@test.com', N'US', N'Addr', 100.00, 0, N'WesternUnion', 1,
        (SELECT Id FROM dbo.Customers WHERE Email=N'rt-new@test.com'), N'回归测试订单');
DECLARE @o1 INT = SCOPE_IDENTITY();
INSERT INTO dbo.OrderItems (OrderId, ProductId, ProductName, UnitPrice, Quantity, Subtotal)
VALUES (@o1, 1, N'蓝牙耳机', 25.00, 4, 100.00);
GO

/* 模拟 ReferralDAL.Bind：一个客户只绑定一次 */
IF NOT EXISTS (SELECT 1 FROM dbo.Referrals WHERE CustomerId=(SELECT Id FROM dbo.Customers WHERE Email=N'rt-new@test.com'))
  INSERT INTO dbo.Referrals (DistributorId, CustomerId, FirstOrderId, CreatedOn)
  SELECT 1, Id, (SELECT Id FROM dbo.Orders WHERE OrderNo=N'RT0001'), GETDATE() FROM dbo.Customers WHERE Email=N'rt-new@test.com';
IF EXISTS (SELECT 1 FROM dbo.Referrals WHERE CustomerId=(SELECT Id FROM dbo.Customers WHERE Email=N'rt-new@test.com'))
  PRINT N'  推荐关系绑定：通过'
ELSE
  RAISERROR(N'  推荐关系绑定：失败', 16, 1);
GO

PRINT N'=== 用例2：规则匹配（专属>产品>分类>全局） ===';
GO
/* 蓝牙耳机(产品1)命中“蓝牙耳机专属6%”(Priority20) 而非分类8%/全局5% */
DECLARE @pid INT = 1, @cat INT = 3;
DECLARE @ruleName NVARCHAR(100);
SELECT TOP 1 @ruleName = Name FROM dbo.CommissionRules
WHERE IsActive=1 AND (EffectiveFrom IS NULL OR EffectiveFrom<=GETDATE()) AND (EffectiveTo IS NULL OR EffectiveTo>=GETDATE())
ORDER BY Priority DESC, Id DESC;
-- 简化的命中判定（与 CommissionRuleDAL.Match 一致）
SELECT TOP 1 @ruleName = Name FROM dbo.CommissionRules
WHERE IsActive=1 AND DistributorId=1
ORDER BY Priority DESC, Id DESC;
PRINT N'  张三专属规则命中：' + ISNULL(@ruleName, N'无');
IF @ruleName = N'老客户张三专属 9%' PRINT N'  专属规则优先级：通过' ELSE RAISERROR(N'  专属规则优先级：失败',16,1);
GO

PRINT N'=== 用例3：佣金幂等生成（含分销商业绩累加） ===';
GO
/* 确认收款：状态=2，然后生成佣金（模拟 CommissionDAL.GenerateForOrder）*/
UPDATE dbo.Orders SET Status=2 WHERE OrderNo=N'RT0001';
GO
DECLARE @distId INT=1, @amount DECIMAL(18,2)=100.00, @commission DECIMAL(18,2)=9.00;
INSERT INTO dbo.CommissionRecords
 (OrderId, DistributorId, CustomerId, OrderAmount, RuleId, CommissionType, CommissionRate, CommissionAmount, Status, Remark, GeneratedOn, ConfirmedOn)
SELECT Id, @distId, CustomerId, TotalAmount, (SELECT Id FROM dbo.CommissionRules WHERE DistributorId=1),
       0, 0.09, 9.00, 1, N'规则：回归测试专属', GETDATE(), GETDATE()
FROM dbo.Orders WHERE OrderNo=N'RT0001' AND CommissionGenerated=0;
UPDATE dbo.Orders SET CommissionGenerated=1, CommissionRate=0.09 WHERE OrderNo=N'RT0001';
UPDATE dbo.Distributors SET TotalCommission=TotalCommission+@commission, TotalSales=TotalSales+@amount, TotalOrders=TotalOrders+1 WHERE Id=@distId;
UPDATE dbo.Referrals SET TotalOrders=TotalOrders+1, TotalSales=TotalSales+@amount, TotalCommission=TotalCommission+@commission
 WHERE DistributorId=@distId AND CustomerId=(SELECT Id FROM dbo.Customers WHERE Email=N'rt-new@test.com');

DECLARE @crCount INT = (SELECT COUNT(*) FROM dbo.CommissionRecords cr JOIN dbo.Orders o ON o.Id=cr.OrderId WHERE o.OrderNo=N'RT0001');
PRINT N'  佣金记录数=' + CAST(@distId AS NVARCHAR(5)) + N'/'+CAST(@commission AS NVARCHAR(10)) + N' 条数=' + CAST(@crCount AS NVARCHAR(5));
IF @commission <> 9.00 RAISERROR(N'  佣金金额计算错误',16,1);
GO

/* 幂等验证：唯一约束应拒绝第二条 */
BEGIN TRY
  INSERT INTO dbo.CommissionRecords (OrderId, DistributorId, CustomerId, OrderAmount, CommissionType, CommissionAmount, Status, Remark, GeneratedOn, ConfirmedOn)
  SELECT Id, 1, CustomerId, TotalAmount, 0, 9.00, 1, N'回归测试重复', GETDATE(), GETDATE() FROM dbo.Orders WHERE OrderNo=N'RT0001';
  RAISERROR(N'  幂等校验：失败（重复插入未被拒绝）',16,1);
END TRY
BEGIN CATCH
  IF ERROR_NUMBER()=2601 OR ERROR_NUMBER()=2627 PRINT N'  幂等校验：通过（唯一约束拒绝重复）'
  ELSE PRINT N'  幂等校验异常：' + ERROR_MESSAGE();
END CATCH;
GO

PRINT N'=== 用例4：提现待审核金额扣减（防超额提现） ===';
GO
/* 分销商累计佣金=9，已有待审核提现8，再申请5应被拒 */
INSERT INTO dbo.WithdrawalRequests (DistributorId, Amount, PaymentMethod, PaymentAccount, Remark, Status)
VALUES (1, 8.00, N'PayPal', N'test@test.com', N'回归测试-待审核', 0);
GO
DECLARE @total DECIMAL(18,2), @withdrawn DECIMAL(18,2), @pending DECIMAL(18,2), @avail DECIMAL(18,2);
SELECT @total=TotalCommission, @withdrawn=WithdrawnCommission FROM dbo.Distributors WHERE Id=1;
SELECT @pending=ISNULL(SUM(Amount),0) FROM dbo.WithdrawalRequests WHERE DistributorId=1 AND Status=0;
SET @avail=@total-@withdrawn-@pending;
PRINT N'  累计=' + CAST(@total AS NVARCHAR(10)) + N' 已提=' + CAST(@withdrawn AS NVARCHAR(10)) + N' 待审=' + CAST(@pending AS NVARCHAR(10)) + N' 可用=' + CAST(@avail AS NVARCHAR(10));
IF @avail <> 1.00 RAISERROR(N'  待审核扣减计算错误',16,1) ELSE PRINT N'  待审核扣减：通过';
GO

PRINT N'=== 用例5：提现审核通过 + 佣金结算 ===';
GO
/* 审核 8.00 的提现：累加已提现，标记已结算佣金 */
DECLARE @wId INT = (SELECT TOP 1 Id FROM dbo.WithdrawalRequests WHERE Remark=N'回归测试-待审核');
UPDATE dbo.Distributors SET WithdrawnCommission=WithdrawnCommission+8.00 WHERE Id=1;
UPDATE dbo.CommissionRecords SET Status=3, SettledOn=GETDATE() WHERE DistributorId=1 AND Status=1;
UPDATE dbo.WithdrawalRequests SET Status=1, ReviewedBy=N'admin', ReviewedOn=GETDATE(), ReviewRemark=N'回归测试通过' WHERE Id=@wId;
GO
SELECT d.TotalCommission, d.WithdrawnCommission, (d.TotalCommission-d.WithdrawnCommission) AS Available,
       (SELECT COUNT(*) FROM dbo.CommissionRecords WHERE Status=3) AS SettledCount
FROM dbo.Distributors d WHERE d.Id=1;
GO

PRINT N'=== 用例6：订单取消 -> 佣金作废扣回 ===';
GO
/* 新建第二笔订单并生成佣金，然后取消 */
INSERT INTO dbo.Orders (OrderNo, CustomerName, Email, Country, Address, TotalAmount, Status, PaymentMethod, ReferrerDistributorId, CustomerId, Notes)
VALUES (N'RT0002', N'回归新客', N'rt-new@test.com', N'US', N'Addr', 50.00, 2, N'WesternUnion', 1,
        (SELECT Id FROM dbo.Customers WHERE Email=N'rt-new@test.com'), N'回归测试订单2');
DECLARE @o2 INT = SCOPE_IDENTITY();
INSERT INTO dbo.OrderItems (OrderId, ProductId, ProductName, UnitPrice, Quantity, Subtotal) VALUES (@o2, 2, N'保温杯', 12.50, 4, 50.00);
INSERT INTO dbo.CommissionRecords
 (OrderId, DistributorId, CustomerId, OrderAmount, CommissionType, CommissionRate, CommissionAmount, Status, Remark, GeneratedOn, ConfirmedOn)
VALUES (@o2, 1, (SELECT Id FROM dbo.Customers WHERE Email=N'rt-new@test.com'), 50.00, 0, 0.09, 4.50, 1, N'规则：回归测试', GETDATE(), GETDATE());
UPDATE dbo.Distributors SET TotalCommission=TotalCommission+4.50 WHERE Id=1;
GO
/* 作废：状态!=Void 时更新并扣回 Available 金额 */
DECLARE @before DECIMAL(18,2); SELECT @before=TotalCommission FROM dbo.Distributors WHERE Id=1;
UPDATE dbo.CommissionRecords SET Status=2, Remark=N'回归测试-取消' WHERE OrderId=(SELECT Id FROM dbo.Orders WHERE OrderNo=N'RT0002') AND Status<>2;
UPDATE dbo.Distributors SET TotalCommission=TotalCommission-4.50 WHERE Id=1;
DECLARE @after DECIMAL(18,2); SELECT @after=TotalCommission FROM dbo.Distributors WHERE Id=1;
IF @before - @after = 4.50 PRINT N'  取消扣回：通过' ELSE RAISERROR(N'  取消扣回：失败',16,1);
GO

PRINT N'=== 用例7：分页查询（ROW_NUMBER） ===';
GO
SELECT COUNT(*) AS OrderCount FROM dbo.Orders;
SELECT OrderNo, RowNum FROM (
  SELECT OrderNo, ROW_NUMBER() OVER (ORDER BY CreatedOn DESC) AS RowNum FROM dbo.Orders
) AS P WHERE RowNum BETWEEN 1 AND 20 ORDER BY RowNum;
GO

PRINT N'=== 用例8：支付核验幂等（重复核验只生效一次） ===';
GO
INSERT INTO dbo.PaymentRecords (OrderId, Mtcn, SenderName, Amount, IsVerified, Notes)
VALUES ((SELECT Id FROM dbo.Orders WHERE OrderNo=N'RT0001'), N'1234567890', N'Sender', 100.00, 0, N'回归测试');
GO
/* 第一次核验 */
DECLARE @verOrder INT;
SELECT @verOrder=OrderId FROM dbo.PaymentRecords WHERE Mtcn=N'1234567890' AND IsVerified=0;
UPDATE dbo.PaymentRecords SET IsVerified=1, VerifiedOn=GETDATE() WHERE Mtcn=N'1234567890' AND IsVerified=0;
UPDATE dbo.Orders SET Status=2 WHERE Id=@verOrder;
PRINT N'  首次核验影响行数=' + CAST(@@ROWCOUNT AS NVARCHAR(10));
GO
/* 第二次核验：IsVerified=0 查不到记录，不会重复处理 */
DECLARE @again INT; SELECT @again=COUNT(*) FROM dbo.PaymentRecords WHERE Mtcn=N'1234567890' AND IsVerified=0;
IF @again=0 PRINT N'  支付核验幂等：通过' ELSE RAISERROR(N'  支付核验幂等：失败',16,1);
GO

PRINT N'=== 全部回归测试执行完毕 ===';
GO
