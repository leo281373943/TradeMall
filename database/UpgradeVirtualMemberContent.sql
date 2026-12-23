/* ============================================================================
   TradeMall 升级脚本：虚拟会员与信任内容（虚拟评价 / 产品问答）
   兼容 MS SQL Server 2008 R2，幂等执行。
     1) Customers 新增 IsVirtual 标记（虚拟会员不可登录前台，仅用于运营评价/问答）
     2) ProductReviews 新增 CustomerId 关联（可选，记录发布者）
     3) 新建 ProductQuestions 产品问答表（下单前咨询重量/尺寸/发货周期等，含商家回答）
     4) 预置虚拟会员、虚拟评价与产品问答演示数据（幂等，不重复插入）
   ============================================================================ */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH(N'dbo.Customers', N'IsVirtual') IS NULL
BEGIN
    ALTER TABLE dbo.Customers ADD IsVirtual BIT NOT NULL DEFAULT(0);
    CREATE INDEX IX_Customers_IsVirtual ON dbo.Customers(IsVirtual);
END
GO

IF COL_LENGTH(N'dbo.ProductReviews', N'CustomerId') IS NULL
BEGIN
    ALTER TABLE dbo.ProductReviews ADD CustomerId INT NULL;
END
GO

IF OBJECT_ID(N'dbo.ProductQuestions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProductQuestions
    (
        Id            INT IDENTITY(1,1) NOT NULL,
        ProductId     INT NOT NULL,
        CustomerId    INT NULL,
        CustomerName  NVARCHAR(100) NOT NULL,
        CustomerEmail NVARCHAR(200) NULL,
        Country       NVARCHAR(100) NULL,
        Question      NVARCHAR(2000) NOT NULL,
        Answer        NVARCHAR(2000) NULL,
        Status        INT NOT NULL DEFAULT(0),   -- 0 Pending, 1 Approved, 2 Rejected
        CreatedOn     DATETIME NOT NULL DEFAULT(GETDATE()),
        AnsweredOn    DATETIME NULL,
        CONSTRAINT PK_ProductQuestions PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Questions_Product FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_ProductQuestions_ProductStatus ON dbo.ProductQuestions(ProductId, Status, CreatedOn DESC);
END
GO

/*-------------------- 预置虚拟会员（PasswordHash 为 NULL，无法登录前台） --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Email = N'olivia.r@virtual.trademall.example')
    INSERT INTO dbo.Customers (Email, Name, Phone, Country, PasswordHash, IsActive, IsVirtual, CreatedOn, LevelId, PointsBalance, TotalSpent)
    VALUES (N'olivia.r@virtual.trademall.example', N'Olivia R.', NULL, N'United States', NULL, 1, 1, DATEADD(DAY, -120, GETDATE()), 1, 0, 0);
IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Email = N'lukas.m@virtual.trademall.example')
    INSERT INTO dbo.Customers (Email, Name, Phone, Country, PasswordHash, IsActive, IsVirtual, CreatedOn, LevelId, PointsBalance, TotalSpent)
    VALUES (N'lukas.m@virtual.trademall.example', N'Lukas M.', NULL, N'Germany', NULL, 1, 1, DATEADD(DAY, -95, GETDATE()), 1, 0, 0);
IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Email = N'hannah.t@virtual.trademall.example')
    INSERT INTO dbo.Customers (Email, Name, Phone, Country, PasswordHash, IsActive, IsVirtual, CreatedOn, LevelId, PointsBalance, TotalSpent)
    VALUES (N'hannah.t@virtual.trademall.example', N'Hannah T.', NULL, N'United Kingdom', NULL, 1, 1, DATEADD(DAY, -70, GETDATE()), 1, 0, 0);
GO

/*-------------------- 预置虚拟会员评价（Approved，前台与真实评价一致展示） --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.ProductReviews WHERE CustomerEmail = N'olivia.r@virtual.trademall.example' AND ProductId = 1)
    INSERT INTO dbo.ProductReviews (ProductId, CustomerId, CustomerName, CustomerEmail, Rating, Title, Content, IsVerifiedPurchase, Status, CreatedOn)
    VALUES (1, (SELECT Id FROM dbo.Customers WHERE Email = N'olivia.r@virtual.trademall.example'),
            N'Olivia R.', N'olivia.r@virtual.trademall.example', 5, N'Great for wholesale resale',
            N'Ordered 40 units for my store. Every pair passed QC, battery life is exactly as listed, and the retail box looks clean. Customers keep coming back for these.',
            1, 1, DATEADD(DAY, -18, GETDATE()));
IF NOT EXISTS (SELECT 1 FROM dbo.ProductReviews WHERE CustomerEmail = N'lukas.m@virtual.trademall.example' AND ProductId = 2)
    INSERT INTO dbo.ProductReviews (ProductId, CustomerId, CustomerName, CustomerEmail, Rating, Title, Content, IsVerifiedPurchase, Status, CreatedOn)
    VALUES (2, (SELECT Id FROM dbo.Customers WHERE Email = N'lukas.m@virtual.trademall.example'),
            N'Lukas M.', N'lukas.m@virtual.trademall.example', 5, N'Solid build, no leaks',
            N'Double-wall stainless steel keeps drinks hot for hours. Bulk carton arrived well protected with no dents. Will reorder for the winter season.',
            1, 1, DATEADD(DAY, -14, GETDATE()));
IF NOT EXISTS (SELECT 1 FROM dbo.ProductReviews WHERE CustomerEmail = N'hannah.t@virtual.trademall.example' AND ProductId = 3)
    INSERT INTO dbo.ProductReviews (ProductId, CustomerId, CustomerName, CustomerEmail, Rating, Title, Content, IsVerifiedPurchase, Status, CreatedOn)
    VALUES (3, (SELECT Id FROM dbo.Customers WHERE Email = N'hannah.t@virtual.trademall.example'),
            N'Hannah T.', N'hannah.t@virtual.trademall.example', 5, N'Exactly as described',
            N'The 1.85" AMOLED display is crisp and the strap feels premium. Shipping to the UK took 9 days with tracking. Very happy with this supplier.',
            1, 1, DATEADD(DAY, -11, GETDATE()));
IF NOT EXISTS (SELECT 1 FROM dbo.ProductReviews WHERE CustomerEmail = N'olivia.r@virtual.trademall.example' AND ProductId = 5)
    INSERT INTO dbo.ProductReviews (ProductId, CustomerId, CustomerName, CustomerEmail, Rating, Title, Content, IsVerifiedPurchase, Status, CreatedOn)
    VALUES (5, (SELECT Id FROM dbo.Customers WHERE Email = N'olivia.r@virtual.trademall.example'),
            N'Olivia R.', N'olivia.r@virtual.trademall.example', 5, N'Fast charger customers love',
            N'GaN 65W runs cool and charges laptops and phones without issue. Plug type matches US outlets. Great margin for bundle deals.',
            1, 1, DATEADD(DAY, -9, GETDATE()));
IF NOT EXISTS (SELECT 1 FROM dbo.ProductReviews WHERE CustomerEmail = N'lukas.m@virtual.trademall.example' AND ProductId = 6)
    INSERT INTO dbo.ProductReviews (ProductId, CustomerId, CustomerName, CustomerEmail, Rating, Title, Content, IsVerifiedPurchase, Status, CreatedOn)
    VALUES (6, (SELECT Id FROM dbo.Customers WHERE Email = N'lukas.m@virtual.trademall.example'),
            N'Lukas M.', N'lukas.m@virtual.trademall.example', 4, N'Reliable power bank',
            N'Magnetic attachment is strong and wireless charging works smoothly. Slightly heavier than expected but capacity is genuine.',
            1, 1, DATEADD(DAY, -6, GETDATE()));
GO

/*-------------------- 预置产品问答（Approved + 商家回答，前台与真实问答一致展示） --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.ProductQuestions WHERE ProductId = 1 AND Question = N'What is the unit weight and box size for bulk shipping?')
    INSERT INTO dbo.ProductQuestions (ProductId, CustomerId, CustomerName, CustomerEmail, Country, Question, Answer, Status, CreatedOn, AnsweredOn)
    VALUES (1, (SELECT Id FROM dbo.Customers WHERE Email = N'olivia.r@virtual.trademall.example'),
            N'Olivia R.', N'olivia.r@virtual.trademall.example', N'United States',
            N'What is the unit weight and box size for bulk shipping?',
            N'Each earbuds unit weighs 48 g including the charging case. Retail box is 9.5 x 6.5 x 3.8 cm; master carton holds 100 units at 6.2 kg. We can also provide a packing list for your freight forwarder.',
            1, DATEADD(DAY, -22, GETDATE()), DATEADD(DAY, -22, GETDATE()));
IF NOT EXISTS (SELECT 1 FROM dbo.ProductQuestions WHERE ProductId = 2 AND Question = N'What is the production and delivery lead time for a 500-unit order?')
    INSERT INTO dbo.ProductQuestions (ProductId, CustomerId, CustomerName, CustomerEmail, Country, Question, Answer, Status, CreatedOn, AnsweredOn)
    VALUES (2, (SELECT Id FROM dbo.Customers WHERE Email = N'lukas.m@virtual.trademall.example'),
            N'Lukas M.', N'lukas.m@virtual.trademall.example', N'Germany',
            N'What is the production and delivery lead time for a 500-unit order?',
            N'Stock items ship within 3-5 business days after payment confirmation. For 500 units with custom logo, production takes about 12-15 days, plus 7-10 days by sea or 4-6 days by air express to EU.',
            1, DATEADD(DAY, -19, GETDATE()), DATEADD(DAY, -19, GETDATE()));
IF NOT EXISTS (SELECT 1 FROM dbo.ProductQuestions WHERE ProductId = 3 AND Question = N'Does the watch come with a CE / RoHS certificate and what is the warranty?')
    INSERT INTO dbo.ProductQuestions (ProductId, CustomerId, CustomerName, CustomerEmail, Country, Question, Answer, Status, CreatedOn, AnsweredOn)
    VALUES (3, (SELECT Id FROM dbo.Customers WHERE Email = N'hannah.t@virtual.trademall.example'),
            N'Hannah T.', N'hannah.t@virtual.trademall.example', N'United Kingdom',
            N'Does the watch come with a CE / RoHS certificate and what is the warranty?',
            N'Yes, CE, RoHS and FCC test reports are available on request. We provide a 12-month warranty against manufacturing defects and 1% spare units on orders over 200 pcs.',
            1, DATEADD(DAY, -16, GETDATE()), DATEADD(DAY, -16, GETDATE()));
IF NOT EXISTS (SELECT 1 FROM dbo.ProductQuestions WHERE ProductId = 5 AND Question = N'Can I get a sample before placing a wholesale order, and what is the MOQ?')
    INSERT INTO dbo.ProductQuestions (ProductId, CustomerId, CustomerName, CustomerEmail, Country, Question, Answer, Status, CreatedOn, AnsweredOn)
    VALUES (5, (SELECT Id FROM dbo.Customers WHERE Email = N'olivia.r@virtual.trademall.example'),
            N'Olivia R.', N'olivia.r@virtual.trademall.example', N'United States',
            N'Can I get a sample before placing a wholesale order, and what is the MOQ?',
            N'Yes, 1-2 samples can be sent by express for quality check; sample cost is refundable against your first bulk order. Standard MOQ is 20 units, and mixed SKUs are welcome in one carton.',
            1, DATEADD(DAY, -12, GETDATE()), DATEADD(DAY, -12, GETDATE()));
IF NOT EXISTS (SELECT 1 FROM dbo.ProductQuestions WHERE ProductId = 6 AND Question = N'Which plug standards and input voltage does the power bank support?')
    INSERT INTO dbo.ProductQuestions (ProductId, CustomerId, CustomerName, CustomerEmail, Country, Question, Answer, Status, CreatedOn, AnsweredOn)
    VALUES (6, (SELECT Id FROM dbo.Customers WHERE Email = N'lukas.m@virtual.trademall.example'),
            N'Lukas M.', N'lukas.m@virtual.trademall.example', N'Germany',
            N'Which plug standards and input voltage does the power bank support?',
            N'It supports 5V/2A USB-C and 5V/2.4A USB-A input, with universal USB-C output. We can supply EU, UK, US or AU power adapters in the retail package at no extra cost for orders over 100 units.',
            1, DATEADD(DAY, -8, GETDATE()), DATEADD(DAY, -8, GETDATE()));
GO

SELECT 'IsVirtualCustomers' AS Item, COUNT(*) AS C FROM dbo.Customers WHERE IsVirtual = 1
UNION ALL SELECT 'VirtualReviews', COUNT(*) FROM dbo.ProductReviews WHERE CustomerId IN (SELECT Id FROM dbo.Customers WHERE IsVirtual = 1)
UNION ALL SELECT 'ProductQuestions', COUNT(*) FROM dbo.ProductQuestions;
