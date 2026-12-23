/* ============================================================================
   TradeMall 演示数据重置脚本
   仅清理 SeedDemoData.sql 生成的数据，恢复系统预置基线：
     2 位预置客户、1 位预置分销商、1 条预置推荐关系、8 个商品、5 个管理员角色。
   执行后再运行 SeedDemoData.sql 即可重新生成一批全新演示数据。
   注意：请勿在已有真实业务数据的环境执行。
   ============================================================================ */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
BEGIN TRAN;
    DELETE FROM dbo.MemberPoints;
    DELETE FROM dbo.WithdrawalRequests;
    DELETE FROM dbo.CommissionRecords;
    DELETE FROM dbo.PaymentRecords;
    DELETE FROM dbo.OrderItems;
    DELETE FROM dbo.Orders;
    DELETE FROM dbo.CustomerAddresses;
    -- 清理测试期间产生的待审问答与孤立提问，保留已发布的运营问答
    DELETE FROM dbo.ProductQuestions WHERE Status <> 1;
    DELETE FROM dbo.ProductQuestions WHERE CustomerId IS NOT NULL AND CustomerId NOT IN (SELECT Id FROM dbo.Customers);
    DELETE FROM dbo.Referrals WHERE Id > 1;
    DELETE FROM dbo.Distributors WHERE Id > 1;
    -- 虚拟会员为运营信任内容（评价/问答的发布者），重置演示数据时保留，避免前台展示失真
    DELETE FROM dbo.Customers WHERE Id > 2 AND IsVirtual = 0;

    UPDATE dbo.Customers SET LevelId = 1, PointsBalance = 0, TotalSpent = 0, LastOrderOn = NULL WHERE Id IN (1, 2);
    UPDATE dbo.Distributors SET LevelId = 1, Status = 1, TotalSales = 798.00, TotalOrders = 4,
           TotalCommission = 71.84, WithdrawnCommission = 0.00, PayPalAccount = NULL WHERE Id = 1;
    UPDATE dbo.Referrals SET TotalOrders = 0, TotalSales = 0.00, TotalCommission = 0.00 WHERE Id = 1;
    DELETE FROM dbo.Settings WHERE SettingKey = N'DemoSeedVersion';

    -- 恢复商品库存基线（下单会扣减库存，重置后保证演示与测试基线可重复）
    UPDATE dbo.Products SET Stock = 320 WHERE Id = 1;  -- Wireless Bluetooth Earbuds Pro
    UPDATE dbo.Products SET Stock = 650 WHERE Id = 2;  -- Stainless Steel Tumbler 500ml
    UPDATE dbo.Products SET Stock = 210 WHERE Id = 3;  -- Minimalist Smart Watch S2
    UPDATE dbo.Products SET Stock = 400 WHERE Id = 4;  -- Portable Bluetooth Speaker 20W
    UPDATE dbo.Products SET Stock = 900 WHERE Id = 5;  -- GaN Fast Charger 65W USB-C
    UPDATE dbo.Products SET Stock = 340 WHERE Id = 6;  -- Magnetic Wireless Power Bank 10000mAh
    UPDATE dbo.Products SET Stock = 280 WHERE Id = 7;  -- Ceramic Coffee Mug Set of 4
    UPDATE dbo.Products SET Stock = 520 WHERE Id = 8;  -- LED Desk Lamp with USB Port

    -- 恢复支付设置基线（测试中断可能遗留自定义商户邮箱）
    UPDATE dbo.Settings SET SettingValue = N'business@example.com' WHERE SettingKey = N'PayPalBusiness';
    UPDATE dbo.Settings SET SettingValue = N'sandbox' WHERE SettingKey = N'PayPalMode';
COMMIT TRAN;
SELECT 'Customers' AS T, COUNT(*) AS C FROM dbo.Customers
UNION ALL SELECT 'Distributors', COUNT(*) FROM dbo.Distributors
UNION ALL SELECT 'Orders', COUNT(*) FROM dbo.Orders
UNION ALL SELECT 'CommissionRecords', COUNT(*) FROM dbo.CommissionRecords
UNION ALL SELECT 'Referrals', COUNT(*) FROM dbo.Referrals;
