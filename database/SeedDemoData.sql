/* ============================================================================
   TradeMall 演示数据填充脚本（幂等）
   ----------------------------------------------------------------------------
   生成规模：
     - 130 位演示会员（含收货地址、积分流水、等级与消费统计）
     - 24 位演示分销商（含申请/正常/冻结/拒绝各种状态、推广码 TMxxxxxxxx）
     - 1200 条订单（覆盖待付款/待核验/已确认收款/已发货/已完成/已取消 6 种状态）
     - 订单明细、支付记录（PayPal / Western Union）、佣金记录、推荐关系、提现申请
   数据自洽：订单金额由明细汇总；支付核验状态与订单状态一致；
             佣金按规则优先级（专属 > 产品 > 等级）生成，付款确认后为「未生效」，
             订单完成满 CommissionHoldDays（默认 10 天）才到账「待提现/已结算」并计入分销账，
             未达完成状态即取消的佣金「已作废」；会员等级/积分/消费与订单联动。
   幂等标记：dbo.Settings.DemoSeedVersion = '1'（已存在则跳过）。
   演示会员统一密码：Demo@2026!（PBKDF2 加盐哈希，可任选一邮箱前台登录体验）。
   注意：演示数据不使用 e2e_ / diag_ 邮箱前缀，不会被 .e2e/cleanup.sql 清理。
   ============================================================================ */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

IF EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'DemoSeedVersion')
BEGIN
    PRINT '=== 演示数据已填充，跳过（如需重新生成，请先删除 DemoSeedVersion 及既有演示数据）===';
    RETURN;
END

BEGIN TRY
BEGIN TRAN;

    DECLARE @Hash NVARCHAR(512) = N'$PBKDF2$10000$AQIDBAUGBwgJCgsMDQ4PEA==$mpU5R0n3sa296WFmfhLI4ZeNcg7xRUJQDcjfZpin1IU=';
    DECLARE @Now DATETIME = GETDATE();

    /* ---------- 0. 数字序列与基础词库 ---------- */
    ;WITH n AS (SELECT 1 AS k UNION ALL SELECT k + 1 FROM n WHERE k < 1200)
    SELECT k INTO #seq FROM n OPTION (MAXRECURSION 0);

    CREATE TABLE #first (nm NVARCHAR(50));
    INSERT INTO #first VALUES
        (N'James'),(N'Mary'),(N'John'),(N'Patricia'),(N'Robert'),(N'Jennifer'),(N'Michael'),(N'Linda'),
        (N'William'),(N'Elizabeth'),(N'David'),(N'Barbara'),(N'Richard'),(N'Susan'),(N'Joseph'),(N'Jessica'),
        (N'Thomas'),(N'Sarah'),(N'Charles'),(N'Karen'),(N'Christopher'),(N'Lisa'),(N'Daniel'),(N'Nancy'),
        (N'Matthew'),(N'Betty'),(N'Anthony'),(N'Margaret'),(N'Mark'),(N'Sandra'),(N'Steven'),(N'Emily');

    CREATE TABLE #last (nm NVARCHAR(50));
    INSERT INTO #last VALUES
        (N'Smith'),(N'Johnson'),(N'Williams'),(N'Brown'),(N'Jones'),(N'Garcia'),(N'Miller'),(N'Davis'),
        (N'Rodriguez'),(N'Martinez'),(N'Hernandez'),(N'Lopez'),(N'Gonzalez'),(N'Wilson'),(N'Anderson'),(N'Thomas'),
        (N'Taylor'),(N'Moore'),(N'Jackson'),(N'Martin'),(N'Lee'),(N'Perez'),(N'Thompson'),(N'White'),
        (N'Harris'),(N'Sanchez'),(N'Clark'),(N'Ramirez'),(N'Lewis'),(N'Robinson'),(N'Walker'),(N'Young');

    CREATE TABLE #country (nm NVARCHAR(100));
    INSERT INTO #country VALUES
        (N'United States'),(N'United Kingdom'),(N'Germany'),(N'Canada'),(N'Australia'),(N'France'),
        (N'Netherlands'),(N'Japan'),(N'United Arab Emirates'),(N'Singapore'),(N'Italy'),(N'Spain'),
        (N'Sweden'),(N'Switzerland'),(N'New Zealand'),(N'South Korea'),(N'Saudi Arabia'),
        (N'Malaysia'),(N'Ireland'),(N'Belgium');

    CREATE TABLE #domain (nm NVARCHAR(100));
    INSERT INTO #domain VALUES
        (N'gmail.com'),(N'outlook.com'),(N'yahoo.com'),(N'hotmail.com'),(N'icloud.com'),(N'protonmail.com');

    SELECT f.nm + N' ' + l.nm AS nm
    INTO #guest_names
    FROM #first f CROSS JOIN #last l;

    /* ---------- 1. 生成并插入 130 位演示会员 ---------- */
    SELECT s.k,
           LOWER(f.nm) + N'.' + LOWER(l.nm) + CAST(s.k AS VARCHAR(10)) + N'@' + d.nm AS Email,
           f.nm + N' ' + l.nm AS Name,
           N'+' + CAST(1 + ABS(CHECKSUM(NEWID())) % 86 AS VARCHAR(10)) + N'-' +
               RIGHT('0000000000' + CAST(2026000000 + s.k AS VARCHAR(10)), 10) AS Phone,
           c.nm AS Country,
           @Hash AS PasswordHash,
           CASE WHEN s.k % 37 = 0 THEN 0 ELSE 1 END AS IsActive,
           DATEADD(HOUR, -(ABS(CHECKSUM(NEWID())) % 12960), @Now) AS CreatedOn,
           ABS(CHECKSUM(NEWID())) % 100000 AS ZipNum,
           N'No. ' + CAST(1 + ABS(CHECKSUM(NEWID())) % 900 AS VARCHAR(10)) + N' Commerce St.' AS Street,
           c.nm + N' City' AS City
    INTO #cust_seed
    FROM #seq s
    CROSS APPLY (SELECT TOP 1 nm FROM #first ORDER BY CHECKSUM(NEWID(), s.k)) f
    CROSS APPLY (SELECT TOP 1 nm FROM #last ORDER BY CHECKSUM(NEWID(), s.k * 3)) l
    CROSS APPLY (SELECT TOP 1 nm FROM #country ORDER BY CHECKSUM(NEWID(), s.k * 5)) c
    CROSS APPLY (SELECT TOP 1 nm FROM #domain ORDER BY CHECKSUM(NEWID(), s.k * 7)) d
    WHERE s.k <= 130;

    CREATE TABLE #ins_cust (Id INT, Email NVARCHAR(400));
    INSERT INTO dbo.Customers (Email, Name, Phone, Country, PasswordHash, IsActive, CreatedOn, LevelId, PointsBalance, TotalSpent)
    OUTPUT INSERTED.Id, INSERTED.Email INTO #ins_cust
    SELECT Email, Name, Phone, Country, PasswordHash, IsActive, CreatedOn, 1, 0, 0
    FROM #cust_seed ORDER BY k;

    CREATE TABLE #cust_map (
        CustomerId INT PRIMARY KEY, k INT, Email NVARCHAR(400), Name NVARCHAR(200),
        Phone NVARCHAR(100), Country NVARCHAR(200), CreatedOn DATETIME,
        ZipNum INT, Street NVARCHAR(200), City NVARCHAR(200), IsActive BIT
    );
    INSERT INTO #cust_map
    SELECT ic.Id, cs.k, cs.Email, cs.Name, cs.Phone, cs.Country, cs.CreatedOn,
           cs.ZipNum, cs.Street, cs.City, cs.IsActive
    FROM #ins_cust ic JOIN #cust_seed cs ON cs.Email = ic.Email;

    /* ---------- 2. 生成并插入 24 位演示分销商（从会员中随机抽样，分布于各活跃层） ---------- */
    SELECT TOP 24 cm.CustomerId INTO #picked FROM #cust_map cm ORDER BY NEWID();
    SELECT p.CustomerId, ROW_NUMBER() OVER (ORDER BY NEWID()) AS dk
    INTO #picked_num FROM #picked p;

    SELECT pn.CustomerId,
           N'TM' + RIGHT('00000000' + CAST(10000000 + pn.dk AS VARCHAR(10)), 8) AS Code,
           CASE WHEN pn.dk <= 18 THEN 1 WHEN pn.dk <= 20 THEN 0
                WHEN pn.dk <= 22 THEN 2 ELSE 3 END AS Status,
           DATEADD(DAY, -(400 + ABS(CHECKSUM(NEWID())) % 300), @Now) AS AppliedOn,
           CASE WHEN pn.dk <= 18 OR pn.dk >= 21
                THEN DATEADD(DAY, -(350 + ABS(CHECKSUM(NEWID())) % 250), @Now) ELSE NULL END AS ApprovedOn,
           CASE WHEN pn.dk <= 18 OR pn.dk >= 21 THEN N'admin' ELSE NULL END AS ApprovedBy,
           N'演示分销商：推广外贸精品，成单返佣' AS Note
    INTO #dist_seed
    FROM #picked_num pn;

    CREATE TABLE #dist_map (Id INT PRIMARY KEY, Code NVARCHAR(40), CustomerId INT, Status INT, LevelId INT);
    INSERT INTO dbo.Distributors
        (CustomerId, Code, LevelId, Status, TotalSales, TotalOrders, TotalCommission, WithdrawnCommission,
         AppliedOn, ApprovedOn, ApprovedBy, Note)
    OUTPUT INSERTED.Id, INSERTED.Code, INSERTED.CustomerId, INSERTED.Status, INSERTED.LevelId INTO #dist_map
    SELECT CustomerId, Code, 1, Status, 0, 0, 0, 0, AppliedOn, ApprovedOn, ApprovedBy, Note
    FROM #dist_seed;

    /* 纳入原有系统预置分销商（Id=1） */
    INSERT INTO #dist_map (Id, Code, CustomerId, Status, LevelId)
    SELECT Id, Code, CustomerId, Status, LevelId FROM dbo.Distributors
    WHERE Id NOT IN (SELECT Id FROM #dist_map);

    CREATE TABLE #approved_dist (Id INT PRIMARY KEY, rn INT);
    INSERT INTO #approved_dist SELECT Id, ROW_NUMBER() OVER (ORDER BY Id)
    FROM #dist_map WHERE Status = 1;

    /* ---------- 3. 会员收货地址 ---------- */
    INSERT INTO dbo.CustomerAddresses (CustomerId, ReceiverName, Phone, Country, Address, City, ZipCode, IsDefault, CreatedOn)
    SELECT cm.CustomerId, cm.Name, cm.Phone, cm.Country, cm.Street, cm.City,
           RIGHT('00000' + CAST(cm.ZipNum AS VARCHAR(10)), 5), 1, cm.CreatedOn
    FROM #cust_map cm;

    /* ---------- 4. 会员与推荐分销商绑定关系 ---------- */
    CREATE TABLE #cust_ref (
        RowNum INT PRIMARY KEY, CustomerId INT UNIQUE, Email NVARCHAR(400), Name NVARCHAR(200),
        Phone NVARCHAR(100), Country NVARCHAR(200), ReferrerDistId INT
    );
    INSERT INTO #cust_ref (RowNum, CustomerId, Email, Name, Phone, Country, ReferrerDistId)
    SELECT ROW_NUMBER() OVER (ORDER BY cm.CustomerId), cm.CustomerId, cm.Email, cm.Name,
           cm.Phone, cm.Country,
           CASE
             WHEN cm.CustomerId IN (SELECT CustomerId FROM #dist_map) THEN NULL  /* 分销商本人不绑定推荐人 */
             WHEN ABS(CHECKSUM(NEWID())) % 100 < 80
                  THEN (SELECT ad.Id FROM #approved_dist ad
                        WHERE ad.rn = 1 + (cm.k * 7 + 3) % (SELECT COUNT(*) FROM #approved_dist))
             ELSE NULL
           END
    FROM #cust_map cm;

    /* 原有客户纳入会员池（客户 2 已由分销商 1 推荐，RowNum 131/132 补齐索引 1..132） */
    INSERT INTO #cust_ref (RowNum, CustomerId, Email, Name, Phone, Country, ReferrerDistId)
    SELECT 130 + c.Id, c.Id, c.Email, c.Name, c.Phone, c.Country,
           CASE WHEN c.Id = 2 THEN 1 ELSE NULL END
    FROM dbo.Customers c
    WHERE c.Id NOT IN (SELECT CustomerId FROM #cust_ref);

    /* ---------- 5. 生成 1200 条订单种子（物化随机数保证字段自洽） ---------- */
    SELECT s.k,
           ABS(CHECKSUM(NEWID())) % 100 AS StatusRnd,
           ABS(CHECKSUM(NEWID())) % 365 AS DaysAgo,
           ABS(CHECKSUM(NEWID())) % 86400 AS SecExtra,
           ABS(CHECKSUM(NEWID())) % 100 AS CustRnd,
           ABS(CHECKSUM(NEWID())) % 100 AS PayRnd,
           ABS(CHECKSUM(NEWID())) % 100 AS DistRnd,
           ABS(CHECKSUM(NEWID())) % 100 AS ShipRnd,
           ABS(CHECKSUM(NEWID())) % 100 AS DiscRnd,
           1 + ABS(CHECKSUM(NEWID())) % 2 AS ItemCount,
           ABS(CHECKSUM(NEWID())) % 48 AS SentHours,
           ABS(CHECKSUM(NEWID())) % 900 AS StreetNo,
           ABS(CHECKSUM(NEWID())) % 100000 AS ZipNum
    INTO #order_rand
    FROM #seq s;

    /* 会员活跃度分层（用同一个 CustRnd 精确分层）：
       0..54   高活跃 25 人（RowNum 1..25）  -> 55% 订单
       55..79  中活跃 35 人（RowNum 26..60） -> 25% 订单
       80..93  低活跃 72 人（RowNum 61..132）-> 14% 订单
       94..99  游客订单                      -> 6% 订单 */
    SELECT r.*,
           CASE
             WHEN r.CustRnd < 55 THEN ABS(CHECKSUM(NEWID())) % 25
             WHEN r.CustRnd < 80 THEN 25 + ABS(CHECKSUM(NEWID())) % 35
             ELSE 60 + ABS(CHECKSUM(NEWID())) % 72 END AS CustIdx
    INTO #order_rand2
    FROM #order_rand r;

    SELECT r.k,
           CASE
             WHEN r.StatusRnd < 8  THEN 0   /* 待付款 8% */
             WHEN r.StatusRnd < 17 THEN 1   /* 已提交汇款信息，待核验 9% */
             WHEN r.StatusRnd < 33 THEN 2   /* 已确认收款 16% */
             WHEN r.StatusRnd < 48 THEN 3   /* 已发货 15% */
             WHEN r.StatusRnd < 90 THEN 4   /* 已完成 42% */
             ELSE 5                         /* 已取消 10% */
           END AS Status,
           DATEADD(SECOND, -(r.DaysAgo * 86400 + r.SecExtra), @Now) AS CreatedOn,
           CASE WHEN r.CustRnd < 94 THEN cr.CustomerId ELSE NULL END AS CustomerId,
           CASE WHEN r.CustRnd < 94 THEN cr.Email
                ELSE N'guest.buyer' + CAST(r.k AS VARCHAR(10)) + N'@globalmail.example' END AS Email,
           CASE WHEN r.CustRnd < 94 THEN cr.Name
                ELSE (SELECT TOP 1 nm FROM #guest_names ORDER BY CHECKSUM(NEWID(), r.k)) END AS CustomerName,
           CASE WHEN r.CustRnd < 94 THEN cr.Phone
                ELSE N'+1-' + RIGHT('0000000000' + CAST(2027000000 + r.k AS VARCHAR(10)), 10) END AS Phone,
           CASE WHEN r.CustRnd < 94 THEN cr.Country
                ELSE (SELECT TOP 1 nm FROM #country ORDER BY CHECKSUM(NEWID(), r.k * 5)) END AS Country,
           CASE WHEN r.CustRnd < 94 THEN N'No. ' + CAST(1 + r.StreetNo AS VARCHAR(10)) + N' Commerce St.'
                ELSE N'No. ' + CAST(1 + r.StreetNo AS VARCHAR(10)) + N' Market Ave.' END AS Address,
           CASE WHEN r.PayRnd < 55 THEN N'PayPal' ELSE N'Western Union' END AS PaymentMethod,
           CASE WHEN r.CustRnd < 94 THEN cr.ReferrerDistId
                WHEN r.DistRnd < 20 THEN (SELECT ad.Id FROM #approved_dist ad
                        WHERE ad.rn = 1 + (r.k * 13 + 5) % (SELECT COUNT(*) FROM #approved_dist))
                ELSE NULL END AS ReferrerDistributorId,
           CASE WHEN r.ShipRnd < 30 THEN 0.00 WHEN r.ShipRnd < 75 THEN 8.50 ELSE 15.00 END AS ShippingFee,
           CASE WHEN r.ShipRnd < 30 THEN N'Standard Air Mail'
                WHEN r.ShipRnd < 70 THEN N'DHL Express'
                WHEN r.ShipRnd < 90 THEN N'FedEx International'
                ELSE N'EMS' END AS ShippingMethod,
           CASE WHEN r.DiscRnd < 20 THEN 1 ELSE 0 END AS HasDiscount,
           r.ItemCount, r.SentHours, r.ZipNum,
           REPLACE(REPLACE(CONVERT(VARCHAR(19),
               DATEADD(SECOND, -(r.DaysAgo * 86400 + r.SecExtra), @Now), 120), '-', ''), ':', '')
               + RIGHT('000000' + CAST(100000 + r.k AS VARCHAR(10)), 6) AS OrderNo
    INTO #order_seed
    FROM #order_rand2 r
    LEFT JOIN #cust_ref cr ON cr.RowNum = r.CustIdx + 1;

    CREATE TABLE #ins_order (Id INT, OrderNo NVARCHAR(60));
    CREATE TABLE #order_map (Id INT PRIMARY KEY, k INT, OrderNo NVARCHAR(60), Status INT, CreatedOn DATETIME, CompletedOn DATETIME, ReferrerDistributorId INT);
    INSERT INTO dbo.Orders
        (OrderNo, CustomerName, Email, Phone, Country, Address, TotalAmount, CustomerId,
         ReferrerDistributorId, CommissionGenerated, Status, PaymentMethod, CreatedOn, UpdatedOn,
         CompletedOn, SubtotalAmount, DiscountAmount, ShippingFee, ShippingMethod)
    OUTPUT INSERTED.Id, INSERTED.OrderNo INTO #ins_order(Id, OrderNo)
    SELECT OrderNo, CustomerName, Email, Phone, Country, Address, 0.00, CustomerId,
           ReferrerDistributorId, 0, Status, PaymentMethod, CreatedOn, CreatedOn,
           /* 已完成订单的完成时间落在 CreatedOn 与现在之间；部分订单完成不足 10 天，用于演示未到账佣金 */
           CASE WHEN Status = 4 THEN
                DATEADD(SECOND, CAST(DATEDIFF(SECOND, CreatedOn, @Now) * (0.15 + (ABS(CHECKSUM(NEWID())) % 70) / 100.0) AS INT), CreatedOn)
           ELSE NULL END,
           0.00, 0.00, ShippingFee, ShippingMethod
    FROM #order_seed ORDER BY k;

    INSERT INTO #order_map (Id, k, OrderNo, Status, CreatedOn, CompletedOn, ReferrerDistributorId)
    SELECT io.Id, os.k, io.OrderNo, os.Status, os.CreatedOn, o.CompletedOn, os.ReferrerDistributorId
    FROM #ins_order io
    JOIN #order_seed os ON os.OrderNo = io.OrderNo
    JOIN dbo.Orders o ON o.Id = io.Id;

    /* ---------- 6. 订单明细并汇总订单金额 ---------- */
    SELECT om.Id AS OrderId,
           p.Id AS ProductId, p.Name AS ProductName,
           ISNULL(p.SalePrice, p.Price) AS UnitPrice,
           p.Moq + ABS(CHECKSUM(NEWID())) % 2 AS Quantity
    INTO #order_items
    FROM #order_map om
    JOIN #order_seed os ON os.k = om.k
    CROSS APPLY (SELECT 1 AS idx UNION ALL SELECT 2 UNION ALL SELECT 3) x
    JOIN dbo.Products p ON p.Id = 1 + (ABS(CHECKSUM(NEWID())) + om.k * 17 + x.idx * 31) % 8
    WHERE x.idx <= os.ItemCount;

    SELECT OrderId, SUM(UnitPrice * Quantity) AS Subtotal
    INTO #order_sub FROM #order_items GROUP BY OrderId;

    UPDATE o SET
        SubtotalAmount = s.Subtotal,
        DiscountAmount = CASE WHEN os.HasDiscount = 1 THEN ROUND(s.Subtotal * 0.05, 2) ELSE 0.00 END,
        TotalAmount = ROUND(s.Subtotal * (CASE WHEN os.HasDiscount = 1 THEN 0.95 ELSE 1.00 END) + os.ShippingFee, 2)
    FROM dbo.Orders o
    JOIN #order_sub s ON s.OrderId = o.Id
    JOIN #order_map om ON om.Id = o.Id
    JOIN #order_seed os ON os.k = om.k;

    INSERT INTO dbo.OrderItems (OrderId, ProductId, ProductName, UnitPrice, Quantity, Subtotal)
    SELECT OrderId, ProductId, ProductName, UnitPrice, Quantity, UnitPrice * Quantity
    FROM #order_items;

    /* ---------- 7. 支付记录（状态与核验一致） ---------- */
    INSERT INTO dbo.PaymentRecords
        (OrderId, Mtcn, SenderName, Amount, SentDate, IsVerified, VerifiedOn, VerifiedBy,
         Notes, CreatedOn, PaymentMethod, TransactionId, PayerEmail, PaymentStatus, CurrencyCode)
    SELECT o.Id,
           CASE WHEN o.PaymentMethod = N'Western Union'
                THEN RIGHT('0000000000' + CAST(3000000000 + o.Id AS VARCHAR(10)), 10) ELSE NULL END,
           CASE WHEN o.PaymentMethod = N'Western Union' THEN o.CustomerName ELSE NULL END,
           o.TotalAmount,
           DATEADD(HOUR, -os.SentHours, os.CreatedOn),
           CASE WHEN o.Status >= 2 THEN 1 ELSE 0 END,
           CASE WHEN o.Status >= 2 THEN DATEADD(HOUR, 6 - os.SentHours, os.CreatedOn) ELSE NULL END,
           CASE WHEN o.Status >= 2 THEN N'admin' ELSE NULL END,
           N'演示数据自动生成的支付记录',
           os.CreatedOn,
           o.PaymentMethod,
           CASE WHEN o.PaymentMethod = N'PayPal'
                THEN N'PAY-' + RIGHT('000000000000' + CAST(100000000000 + o.Id AS VARCHAR(12)), 12) ELSE NULL END,
           CASE WHEN o.PaymentMethod = N'PayPal' THEN o.Email ELSE NULL END,
           CASE WHEN o.PaymentMethod = N'PayPal'
                THEN CASE WHEN o.Status >= 2 THEN N'Completed' ELSE N'Pending' END ELSE NULL END,
           CASE WHEN o.PaymentMethod = N'PayPal' THEN N'USD' ELSE NULL END
    FROM dbo.Orders o
    JOIN #order_map om ON om.Id = o.Id
    JOIN #order_seed os ON os.k = om.k
    WHERE o.Status >= 1;

    /* ---------- 8. 先按业绩更新分销商累计销量并核定等级 ---------- */
    UPDATE d SET
        TotalSales  = d.TotalSales + s.Sales,
        TotalOrders = d.TotalOrders + s.Cnt,
        LevelId = CASE
            WHEN (d.TotalSales + s.Sales) >= 5000 AND (d.TotalOrders + s.Cnt) >= 30 THEN 3
            WHEN (d.TotalSales + s.Sales) >= 1000 AND (d.TotalOrders + s.Cnt) >= 10 THEN 2
            ELSE 1 END
    FROM dbo.Distributors d
    JOIN (
        SELECT ReferrerDistributorId AS Did, SUM(TotalAmount) AS Sales, COUNT(*) AS Cnt
        FROM dbo.Orders
        WHERE OrderNo IN (SELECT OrderNo FROM #order_map)
          AND Status <> 5 AND ReferrerDistributorId IS NOT NULL
        GROUP BY ReferrerDistributorId
    ) s ON s.Did = d.Id;

    /* ---------- 9. 佣金记录（付款确认后生成未生效佣金，完成满等待期到账，未达完成作废） ---------- */
    DECLARE @HoldDays INT = 10;
    SELECT @HoldDays = ISNULL(CAST(SettingValue AS INT), 10) FROM dbo.Settings WHERE SettingKey = N'CommissionHoldDays';

    SELECT o.Id AS OrderId, o.OrderNo, o.CustomerId, o.TotalAmount AS OrderAmount,
           o.ReferrerDistributorId AS DistributorId, o.CreatedOn, o.CompletedOn, o.Status,
           d.Code, dl.CommissionRate AS LevelRate,
           CASE
             WHEN d.Code = N'TMSAN001' THEN 4
             WHEN EXISTS (SELECT 1 FROM #order_items i WHERE i.OrderId = o.Id AND i.ProductId = 2) THEN 2
             ELSE NULL
           END AS RuleId,
           CASE
             WHEN d.Code = N'TMSAN001' THEN CAST(0.09 AS DECIMAL(5,4))   /* 分销商专属 9%，封顶 100 */
             WHEN EXISTS (SELECT 1 FROM #order_items i WHERE i.OrderId = o.Id AND i.ProductId = 2)
                  THEN CAST(0.08 AS DECIMAL(5,4))                       /* 产品规则 8%，封顶 200 */
             ELSE dl.CommissionRate END AS Rate,
           CASE
             WHEN d.Code = N'TMSAN001' THEN N'规则：老客户推荐专属'
             WHEN EXISTS (SELECT 1 FROM #order_items i WHERE i.OrderId = o.Id AND i.ProductId = 2)
                  THEN N'规则：家居爆款产品返佣'
             ELSE N'按等级/默认比例' END AS Remark
    INTO #commission_seed
    FROM dbo.Orders o
    JOIN dbo.Distributors d ON d.Id = o.ReferrerDistributorId AND d.Status = 1
    JOIN dbo.DistributorLevels dl ON dl.Id = d.LevelId
    WHERE o.OrderNo IN (SELECT OrderNo FROM #order_map)
      AND o.Status IN (2, 3, 4);

    SELECT cs.*,
           CASE
             WHEN cs.Rate = 0.09 AND ROUND(cs.OrderAmount * cs.Rate, 2) > 100 THEN CAST(100.00 AS DECIMAL(18,2))
             WHEN cs.Rate = 0.08 AND ROUND(cs.OrderAmount * cs.Rate, 2) > 200 THEN CAST(200.00 AS DECIMAL(18,2))
             ELSE ROUND(cs.OrderAmount * cs.Rate, 2)
           END AS CommissionAmount,
           CASE WHEN cs.Status = 4 THEN DATEADD(DAY, @HoldDays, cs.CompletedOn) ELSE NULL END AS AvailableOn
    INTO #commission_amount FROM #commission_seed cs;

    /* 状态：已完成且满等待期 -> 待提现/已结算；已完成未满等待期或仅付款确认 -> 未生效(0) */
    SELECT ca.*,
           CASE
             WHEN ca.Status = 4 AND ca.AvailableOn <= @Now
                  THEN CASE WHEN ca.AvailableOn < DATEADD(DAY, -45, @Now) THEN 3 ELSE 1 END
             ELSE 0
           END AS CommStatus
    INTO #commission_final FROM #commission_amount ca;

    INSERT INTO dbo.CommissionRecords
        (OrderId, DistributorId, CustomerId, OrderAmount, RuleId, CommissionType,
         CommissionRate, CommissionAmount, Status, Remark, GeneratedOn, ConfirmedOn, SettledOn, AvailableOn)
    SELECT OrderId, DistributorId, CustomerId, OrderAmount, RuleId, 0,
           Rate, CommissionAmount, CommStatus,
           CASE WHEN CommStatus IN (1, 3) THEN Remark + N'（订单完成满等待期已到账）' ELSE Remark END,
           DATEADD(DAY, 1, CreatedOn),
           CASE WHEN CommStatus IN (1, 3) THEN AvailableOn ELSE NULL END,
           CASE WHEN CommStatus = 3 THEN DATEADD(DAY, 20, AvailableOn) ELSE NULL END,
           AvailableOn
    FROM #commission_final;

    /* 已取消订单：演示少量"付款后取消 -> 佣金作废"记录（不计入账上） */
    INSERT INTO dbo.CommissionRecords
        (OrderId, DistributorId, CustomerId, OrderAmount, RuleId, CommissionType,
         CommissionRate, CommissionAmount, Status, Remark, GeneratedOn, ConfirmedOn, SettledOn, AvailableOn)
    SELECT o.Id, o.ReferrerDistributorId, o.CustomerId, o.TotalAmount, NULL, 0,
           NULL, ROUND(o.TotalAmount * dl.CommissionRate, 2), 2,
           N'订单未达完成状态，佣金作废', DATEADD(DAY, 1, o.CreatedOn), NULL, NULL, NULL
    FROM dbo.Orders o
    JOIN #order_map om ON om.Id = o.Id
    JOIN dbo.Distributors d ON d.Id = o.ReferrerDistributorId AND d.Status = 1
    JOIN dbo.DistributorLevels dl ON dl.Id = d.LevelId
    WHERE o.Status = 5 AND o.Id % 7 = 0
      AND NOT EXISTS (SELECT 1 FROM dbo.CommissionRecords cr WHERE cr.OrderId = o.Id);

    UPDATE o SET CommissionGenerated = 1, CommissionRate = cf.Rate
    FROM dbo.Orders o JOIN #commission_final cf ON cf.OrderId = o.Id;

    /* 仅已到账（待提现/已结算）佣金计入分销商累计佣金账 */
    UPDATE d SET TotalCommission = d.TotalCommission + c.SumAmt
    FROM dbo.Distributors d
    JOIN (SELECT DistributorId, SUM(CommissionAmount) AS SumAmt FROM #commission_final
          WHERE CommStatus IN (1, 3) GROUP BY DistributorId) c
      ON c.DistributorId = d.Id;

    /* 推荐关系汇总（订单业绩按全部计佣订单，累计佣金仅计已到账） */
    SELECT DistributorId, CustomerId, MIN(OrderId) AS FirstOrderId,
           COUNT(*) AS Cnt, SUM(OrderAmount) AS Sales,
           SUM(CASE WHEN CommStatus IN (1, 3) THEN CommissionAmount ELSE 0 END) AS Comm,
           MIN(CreatedOn) AS FirstOn
    INTO #ref_seed
    FROM #commission_final WHERE CustomerId IS NOT NULL
    GROUP BY DistributorId, CustomerId;

    UPDATE r SET
        TotalOrders = r.TotalOrders + rs.Cnt,
        TotalSales  = r.TotalSales + rs.Sales,
        TotalCommission = r.TotalCommission + rs.Comm
    FROM dbo.Referrals r
    JOIN #ref_seed rs ON rs.DistributorId = r.DistributorId AND rs.CustomerId = r.CustomerId;

    INSERT INTO dbo.Referrals (DistributorId, CustomerId, FirstOrderId, TotalOrders, TotalSales, TotalCommission, CreatedOn)
    SELECT rs.DistributorId, rs.CustomerId, rs.FirstOrderId, rs.Cnt, rs.Sales, rs.Comm, rs.FirstOn
    FROM #ref_seed rs
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Referrals r
                      WHERE r.DistributorId = rs.DistributorId AND r.CustomerId = rs.CustomerId);

    /* ---------- 10. 会员消费统计、等级与积分流水 ---------- */
    SELECT c.Id AS CustomerId, ISNULL(SUM(o.TotalAmount), 0) AS Spent, MAX(o.CreatedOn) AS LastOrderOn
    INTO #cust_spent
    FROM dbo.Customers c
    LEFT JOIN dbo.Orders o ON o.CustomerId = c.Id AND o.Status <> 5
    GROUP BY c.Id;

    UPDATE c SET
        TotalSpent = cs.Spent,
        LastOrderOn = cs.LastOrderOn,
        LevelId = ISNULL((SELECT TOP 1 ml.Id FROM dbo.MemberLevels ml
                          WHERE ml.IsActive = 1 AND ml.MinSpent <= cs.Spent
                          ORDER BY ml.MinSpent DESC, ml.SortOrder DESC), 1)
    FROM dbo.Customers c JOIN #cust_spent cs ON cs.CustomerId = c.Id;

    SELECT o.CustomerId, o.OrderNo, o.CreatedOn,
           CAST(ROUND(o.TotalAmount * ml.PointsRate, 0) AS INT) AS Points
    INTO #points_seed
    FROM dbo.Orders o
    JOIN dbo.Customers c ON c.Id = o.CustomerId
    JOIN dbo.MemberLevels ml ON ml.Id = c.LevelId
    WHERE o.OrderNo IN (SELECT OrderNo FROM #order_map)
      AND o.Status IN (2, 3, 4) AND o.CustomerId IS NOT NULL;

    SELECT ps.*, ROW_NUMBER() OVER (PARTITION BY ps.CustomerId ORDER BY ps.CreatedOn, ps.OrderNo) AS rn
    INTO #points_ranked FROM #points_seed ps;

    SELECT pr.*,
           (SELECT SUM(pr2.Points) FROM #points_ranked pr2
            WHERE pr2.CustomerId = pr.CustomerId AND pr2.rn <= pr.rn) AS BalanceAfter
    INTO #points_final FROM #points_ranked pr;

    INSERT INTO dbo.MemberPoints (CustomerId, ChangeAmount, BalanceAfter, Type, RelatedOrderNo, Remark, CreatedOn)
    SELECT CustomerId, Points, BalanceAfter, 1, OrderNo,
           N'订单 ' + OrderNo + N' 消费获得积分', CreatedOn
    FROM #points_final WHERE Points > 0;

    /* 少量积分兑换流水 */
    INSERT INTO dbo.MemberPoints (CustomerId, ChangeAmount, BalanceAfter, Type, RelatedOrderNo, Remark, CreatedOn)
    SELECT CustomerId, -500, BalanceAfter - 500, 2, NULL, N'积分兑换优惠券', DATEADD(DAY, 5, CreatedOn)
    FROM (
        SELECT CustomerId, MAX(BalanceAfter) AS BalanceAfter, MAX(CreatedOn) AS CreatedOn
        FROM #points_final GROUP BY CustomerId
    ) x
    WHERE x.BalanceAfter >= 500 AND x.CustomerId % 15 = 0;

    UPDATE c SET PointsBalance = ISNULL(b.Bal, 0)
    FROM dbo.Customers c
    LEFT JOIN (SELECT CustomerId, SUM(ChangeAmount) AS Bal FROM dbo.MemberPoints GROUP BY CustomerId) b
      ON b.CustomerId = c.Id;

    /* ---------- 11. 收款 PayPal 账号、提现申请与已提现累计（新规则） ---------- */
    /* 11.1 分销商设置收款 PayPal 账号 */
    UPDATE dbo.Distributors
       SET PayPalAccount = N'paypal.demo' + RIGHT('0000' + CAST(Id AS VARCHAR(10)), 4) + N'@globalmail.example'
     WHERE PayPalAccount IS NULL;

    /* 11.2 每位分销商最多一笔提现申请（固定 100 美元，天然满足每月一次），
             状态按 Id 取模覆盖 待审核(0)/审核通过待打款(3)/已完成(1)/已拒绝(2)/无申请 */
    SELECT d.Id AS DistributorId,
           CAST(100.00 AS DECIMAL(18,2)) AS Amount,
           CASE d.Id % 5
                WHEN 0 THEN 0   /* 待审核 */
                WHEN 1 THEN 3   /* 审核通过·待打款 */
                WHEN 2 THEN 1   /* 已完成 */
                WHEN 3 THEN 2   /* 已拒绝 */
                ELSE -1 END AS WdStatus,   /* -1 表示无申请 */
           DATEADD(MONTH, -(d.Id % 6 + 1), DATEADD(DAY, -(d.Id % 20), @Now)) AS CreatedOn
    INTO #wd_seed
    FROM dbo.Distributors d
    WHERE d.Status = 1 AND d.TotalCommission >= 100;

    INSERT INTO dbo.WithdrawalRequests
        (DistributorId, Amount, PaymentMethod, PaymentAccount, Remark,
         Status, ReviewedBy, ReviewedOn, ReviewRemark, PaidOn, PaidBy, CreatedOn)
    SELECT ws.DistributorId, ws.Amount, N'PayPal', d.PayPalAccount,
           N'演示数据自动生成的佣金提现申请',
           ws.WdStatus,
           CASE WHEN ws.WdStatus IN (1, 2, 3) THEN N'admin' ELSE NULL END,
           CASE WHEN ws.WdStatus IN (1, 2, 3) THEN DATEADD(DAY, 2, ws.CreatedOn) ELSE NULL END,
           CASE WHEN ws.WdStatus = 2 THEN N'收款账号信息不符，请核对后重新提交'
                WHEN ws.WdStatus = 3 THEN N'审核通过，等待线下 PayPal 打款'
                WHEN ws.WdStatus = 1 THEN N'已通过 PayPal 线下打款'
                ELSE NULL END,
           CASE WHEN ws.WdStatus = 1 THEN DATEADD(DAY, 3, ws.CreatedOn) ELSE NULL END,
           CASE WHEN ws.WdStatus = 1 THEN N'admin' ELSE NULL END,
           ws.CreatedOn
    FROM #wd_seed ws
    JOIN dbo.Distributors d ON d.Id = ws.DistributorId
    WHERE ws.WdStatus >= 0;

    /* 仅「已完成」的提现计入已打款累计 */
    UPDATE d SET WithdrawnCommission = d.WithdrawnCommission + w.Amount
    FROM dbo.Distributors d
    JOIN (SELECT DistributorId, Amount FROM dbo.WithdrawalRequests
          WHERE Status = 1 AND DistributorId IN (SELECT DistributorId FROM #wd_seed)) w
      ON w.DistributorId = d.Id;

    /* ---------- 12. 写入幂等标记并输出统计 ---------- */
    INSERT INTO dbo.Settings (SettingKey, SettingValue, Description, UpdatedOn)
    VALUES (N'DemoSeedVersion', N'1', N'演示数据填充版本（130 会员 / 24 分销商 / 1200 订单）', @Now);

    SELECT 'Customers' AS T, COUNT(*) AS C FROM dbo.Customers
    UNION ALL SELECT 'CustomerAddresses', COUNT(*) FROM dbo.CustomerAddresses
    UNION ALL SELECT 'Distributors', COUNT(*) FROM dbo.Distributors
    UNION ALL SELECT 'Orders', COUNT(*) FROM dbo.Orders
    UNION ALL SELECT 'OrderItems', COUNT(*) FROM dbo.OrderItems
    UNION ALL SELECT 'PaymentRecords', COUNT(*) FROM dbo.PaymentRecords
    UNION ALL SELECT 'CommissionRecords', COUNT(*) FROM dbo.CommissionRecords
    UNION ALL SELECT 'Referrals', COUNT(*) FROM dbo.Referrals
    UNION ALL SELECT 'MemberPoints', COUNT(*) FROM dbo.MemberPoints
    UNION ALL SELECT 'WithdrawalRequests', COUNT(*) FROM dbo.WithdrawalRequests;

    COMMIT TRAN;
    PRINT '=== 演示数据填充完成 ===';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
    DECLARE @msg NVARCHAR(4000) = ERROR_MESSAGE();
    RAISERROR('演示数据填充失败：%s', 16, 1, @msg);
END CATCH
