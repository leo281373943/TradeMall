/*=============================================================
 TradeMall 外贸商城数据库脚本
 目标服务器: Microsoft SQL Server 2008 R2
 说明: 创建数据库、表、索引、约束与示例数据
=============================================================*/

IF DB_ID(N'TradeMall') IS NULL
BEGIN
    CREATE DATABASE TradeMall;
END
GO

USE TradeMall;
GO

/* 重新执行脚本时，按外键依赖的反序清理旧表 */
IF OBJECT_ID(N'dbo.WithdrawalRequests', N'U') IS NOT NULL DROP TABLE dbo.WithdrawalRequests;
IF OBJECT_ID(N'dbo.CommissionRecords', N'U') IS NOT NULL DROP TABLE dbo.CommissionRecords;
IF OBJECT_ID(N'dbo.Referrals', N'U') IS NOT NULL DROP TABLE dbo.Referrals;
IF OBJECT_ID(N'dbo.PaymentRecords', N'U') IS NOT NULL DROP TABLE dbo.PaymentRecords;
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.CommissionRules', N'U') IS NOT NULL DROP TABLE dbo.CommissionRules;
IF OBJECT_ID(N'dbo.Distributors', N'U') IS NOT NULL DROP TABLE dbo.Distributors;
IF OBJECT_ID(N'dbo.DistributorLevels', N'U') IS NOT NULL DROP TABLE dbo.DistributorLevels;
IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL DROP TABLE dbo.Customers;
IF OBJECT_ID(N'dbo.Settings', N'U') IS NOT NULL DROP TABLE dbo.Settings;
IF OBJECT_ID(N'dbo.ProductImages', N'U') IS NOT NULL DROP TABLE dbo.ProductImages;
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.Categories', N'U') IS NOT NULL DROP TABLE dbo.Categories;
IF OBJECT_ID(N'dbo.Admins', N'U') IS NOT NULL DROP TABLE dbo.Admins;
GO

/*-------------------- 分类表 --------------------*/
IF OBJECT_ID(N'dbo.Categories', N'U') IS NOT NULL DROP TABLE dbo.Categories;
GO
CREATE TABLE dbo.Categories
(
    Id              INT IDENTITY(1,1) NOT NULL,
    ParentId        INT NULL,
    Name            NVARCHAR(100) NOT NULL,
    Slug            NVARCHAR(200) NOT NULL,
    Description     NVARCHAR(MAX) NULL,
    SortOrder       INT NOT NULL DEFAULT(0),
    IsActive        BIT NOT NULL DEFAULT(1),
    MetaTitle       NVARCHAR(200) NULL,
    MetaDescription NVARCHAR(500) NULL,
    MetaKeywords    NVARCHAR(500) NULL,
    CreatedOn       DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_Categories PRIMARY KEY CLUSTERED (Id)
);
GO

/*-------------------- 产品表 --------------------*/
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL DROP TABLE dbo.Products;
GO
CREATE TABLE dbo.Products
(
    Id               INT IDENTITY(1,1) NOT NULL,
    CategoryId       INT NOT NULL,
    Name             NVARCHAR(200) NOT NULL,
    Slug             NVARCHAR(250) NOT NULL,
    ModelNumber      NVARCHAR(50) NULL,
    ShortDescription NVARCHAR(500) NULL,
    Description      NVARCHAR(MAX) NULL,
    Price            DECIMAL(18,2) NOT NULL,
    Stock            INT NOT NULL DEFAULT(0),
    MainImage        NVARCHAR(300) NULL,
    VideoUrl         NVARCHAR(500) NULL,
    VideoProvider    NVARCHAR(20) NULL,      -- youtube / vimeo / html5
    IsFeatured       BIT NOT NULL DEFAULT(0),
    IsActive         BIT NOT NULL DEFAULT(1),
    MetaTitle        NVARCHAR(200) NULL,
    MetaDescription  NVARCHAR(500) NULL,
    MetaKeywords     NVARCHAR(500) NULL,
    CreatedOn        DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_Products PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(Id)
);
GO

/*-------------------- 产品多图表 --------------------*/
IF OBJECT_ID(N'dbo.ProductImages', N'U') IS NOT NULL DROP TABLE dbo.ProductImages;
GO
CREATE TABLE dbo.ProductImages
(
    Id        INT IDENTITY(1,1) NOT NULL,
    ProductId INT NOT NULL,
    ImageUrl  NVARCHAR(300) NOT NULL,
    AltText   NVARCHAR(200) NULL,
    SortOrder INT NOT NULL DEFAULT(0),
    CONSTRAINT PK_ProductImages PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_ProductImages_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE
);
GO

/*-------------------- 订单主表 --------------------*/
/* Status: 0=待付款 1=已提交MTCN待核验 2=已确认收款 3=已发货 4=已完成 5=已取消 */
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL DROP TABLE dbo.Orders;
GO
CREATE TABLE dbo.Orders
(
    Id            INT IDENTITY(1,1) NOT NULL,
    OrderNo       NVARCHAR(30) NOT NULL,
    CustomerName  NVARCHAR(100) NOT NULL,
    Email         NVARCHAR(200) NOT NULL,
    Phone         NVARCHAR(50) NULL,
    Country       NVARCHAR(100) NOT NULL,
    Address       NVARCHAR(500) NOT NULL,
    TotalAmount   DECIMAL(18,2) NOT NULL,
    /* 分销字段：客户Id、推荐分销商Id、下单时锁定的佣金比例、是否已生成佣金 */
    CustomerId    INT NULL,
    ReferrerDistributorId INT NULL,
    CommissionRate DECIMAL(5,4) NULL,
    CommissionGenerated BIT NOT NULL DEFAULT(0),
    Status        INT NOT NULL DEFAULT(0),
    PaymentMethod NVARCHAR(50) NOT NULL DEFAULT(N'WesternUnion'),
    Mtcn          NVARCHAR(50) NULL,
    SenderName    NVARCHAR(100) NULL,
    Notes         NVARCHAR(MAX) NULL,
    CreatedOn     DATETIME NOT NULL DEFAULT(GETDATE()),
    UpdatedOn     DATETIME NULL,
    CompletedOn   DATETIME NULL,
    CONSTRAINT PK_Orders PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Orders_OrderNo UNIQUE (OrderNo)
);
GO

/*-------------------- 订单明细表 --------------------*/
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NOT NULL DROP TABLE dbo.OrderItems;
GO
CREATE TABLE dbo.OrderItems
(
    Id          INT IDENTITY(1,1) NOT NULL,
    OrderId     INT NOT NULL,
    ProductId   INT NOT NULL,
    ProductName NVARCHAR(200) NOT NULL,
    UnitPrice   DECIMAL(18,2) NOT NULL,
    Quantity    INT NOT NULL,
    Subtotal    DECIMAL(18,2) NOT NULL,
    CONSTRAINT PK_OrderItems PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id) ON DELETE CASCADE
);
GO

/*-------------------- 西联汇款记录表 --------------------*/
IF OBJECT_ID(N'dbo.PaymentRecords', N'U') IS NOT NULL DROP TABLE dbo.PaymentRecords;
GO
CREATE TABLE dbo.PaymentRecords
(
    Id            INT IDENTITY(1,1) NOT NULL,
    OrderId       INT NOT NULL,
    PaymentMethod NVARCHAR(30) NOT NULL DEFAULT(N'WesternUnion'),
    Mtcn          NVARCHAR(50) NULL,
    SenderName    NVARCHAR(100) NULL,
    Amount        DECIMAL(18,2) NULL,
    SentDate      DATETIME NULL,
    /* PayPal 标准支付字段 */
    TransactionId NVARCHAR(100) NULL,
    PayerEmail    NVARCHAR(200) NULL,
    PaymentStatus NVARCHAR(40) NULL,
    CurrencyCode  NVARCHAR(10) NULL,
    IsVerified    BIT NOT NULL DEFAULT(0),
    VerifiedOn    DATETIME NULL,
    VerifiedBy    NVARCHAR(100) NULL,
    Notes         NVARCHAR(MAX) NULL,
    CreatedOn     DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_PaymentRecords PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_PaymentRecords_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id) ON DELETE CASCADE
);
GO
CREATE UNIQUE INDEX UQ_PaymentRecords_TransactionId ON dbo.PaymentRecords (TransactionId) WHERE TransactionId IS NOT NULL;
GO
CREATE UNIQUE NONCLUSTERED INDEX UX_PaymentRecords_Mtcn ON dbo.PaymentRecords (Mtcn) WHERE Mtcn IS NOT NULL AND Mtcn <> N'';
GO
CREATE INDEX IX_PaymentRecords_Method ON dbo.PaymentRecords (PaymentMethod, IsVerified, CreatedOn DESC);
GO

/*-------------------- 管理员角色表 --------------------*/
IF OBJECT_ID(N'dbo.AdminRoles', N'U') IS NOT NULL DROP TABLE dbo.AdminRoles;
GO
CREATE TABLE dbo.AdminRoles
(
    Id          INT IDENTITY(1,1) NOT NULL,
    Name        NVARCHAR(50) NOT NULL,
    Code        NVARCHAR(50) NOT NULL,
    Description NVARCHAR(200) NULL,
    Permissions NVARCHAR(MAX) NOT NULL DEFAULT(N''),
    IsSystem    BIT NOT NULL DEFAULT(0),
    IsActive    BIT NOT NULL DEFAULT(1),
    CreatedOn   DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_AdminRoles PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_AdminRoles_Code UNIQUE (Code)
);
GO

/*-------------------- 管理员表 --------------------*/
IF OBJECT_ID(N'dbo.Admins', N'U') IS NOT NULL DROP TABLE dbo.Admins;
GO
CREATE TABLE dbo.Admins
(
    Id           INT IDENTITY(1,1) NOT NULL,
    Username     NVARCHAR(50) NOT NULL,
    PasswordHash NVARCHAR(256) NOT NULL,
    DisplayName  NVARCHAR(100) NULL,
    RoleId       INT NULL,
    LastLoginOn  DATETIME NULL,
    LastLoginIp  NVARCHAR(64) NULL,
    IsActive     BIT NOT NULL DEFAULT(1),
    CreatedOn    DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_Admins PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Admins_Username UNIQUE (Username),
    CONSTRAINT FK_Admins_AdminRoles FOREIGN KEY (RoleId) REFERENCES dbo.AdminRoles (Id)
);
GO
CREATE INDEX IX_Admins_RoleId ON dbo.Admins (RoleId);
GO

/*=============================================================
 分销商模块
 业务链路：老客户申请成为分销商 -> 获得专属推广码 ->
 新客户通过推广码下单并绑定推荐关系 -> 订单成单（确认收款）后
 按可配置规则生成佣金 -> 分销商申请提现 -> 后台审核打款
=============================================================*/

/*-------------------- 系统参数设置 --------------------*/
IF OBJECT_ID(N'dbo.Settings', N'U') IS NOT NULL DROP TABLE dbo.Settings;
GO
CREATE TABLE dbo.Settings
(
    Id          INT IDENTITY(1,1) NOT NULL,
    SettingKey  NVARCHAR(100) NOT NULL,
    SettingValue NVARCHAR(500) NOT NULL,
    Description NVARCHAR(300) NULL,
    UpdatedOn   DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_Settings PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Settings_Key UNIQUE (SettingKey)
);
GO

/*-------------------- 客户表 --------------------*/
IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL DROP TABLE dbo.Customers;
GO
CREATE TABLE dbo.Customers
(
    Id          INT IDENTITY(1,1) NOT NULL,
    Email       NVARCHAR(200) NOT NULL,
    Name        NVARCHAR(100) NOT NULL,
    Phone       NVARCHAR(50) NULL,
    Country     NVARCHAR(100) NULL,
    PasswordHash NVARCHAR(200) NULL,
    IsActive    BIT NOT NULL DEFAULT(1),
    IsVirtual   BIT NOT NULL DEFAULT(0),   -- 1 表示运营虚拟会员（不可登录，仅用于发布评价/问答）
    CreatedOn   DATETIME NOT NULL DEFAULT(GETDATE()),
    LastOrderOn DATETIME NULL,
    CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Customers_Email UNIQUE (Email)
);
GO

/*-------------------- 分销商等级 --------------------*/
IF OBJECT_ID(N'dbo.DistributorLevels', N'U') IS NOT NULL DROP TABLE dbo.DistributorLevels;
GO
CREATE TABLE dbo.DistributorLevels
(
    Id            INT NOT NULL,
    Name          NVARCHAR(50) NOT NULL,
    CommissionRate DECIMAL(5,4) NOT NULL DEFAULT(0.0500),
    MinOrders     INT NOT NULL DEFAULT(0),
    MinSalesAmount DECIMAL(18,2) NOT NULL DEFAULT(0),
    SortOrder     INT NOT NULL DEFAULT(0),
    Description   NVARCHAR(300) NULL,
    CONSTRAINT PK_DistributorLevels PRIMARY KEY (Id)
);
GO

/*-------------------- 分销商 --------------------*/
/* Status: 0=申请中 1=正常 2=已冻结 3=已拒绝 */
IF OBJECT_ID(N'dbo.Distributors', N'U') IS NOT NULL DROP TABLE dbo.Distributors;
GO
CREATE TABLE dbo.Distributors
(
    Id             INT IDENTITY(1,1) NOT NULL,
    CustomerId     INT NOT NULL,
    Code           NVARCHAR(20) NOT NULL,
    LevelId        INT NOT NULL DEFAULT(1),
    Status         INT NOT NULL DEFAULT(0),
    TotalSales     DECIMAL(18,2) NOT NULL DEFAULT(0),
    TotalOrders    INT NOT NULL DEFAULT(0),
    TotalCommission DECIMAL(18,2) NOT NULL DEFAULT(0),
    WithdrawnCommission DECIMAL(18,2) NOT NULL DEFAULT(0),
    PayPalAccount  NVARCHAR(200) NULL,
    AppliedOn      DATETIME NOT NULL DEFAULT(GETDATE()),
    ApprovedOn     DATETIME NULL,
    ApprovedBy     NVARCHAR(50) NULL,
    Note           NVARCHAR(500) NULL,
    CONSTRAINT PK_Distributors PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Distributors_Customer UNIQUE (CustomerId),
    CONSTRAINT UQ_Distributors_Code UNIQUE (Code),
    CONSTRAINT FK_Distributors_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
    CONSTRAINT FK_Distributors_Levels FOREIGN KEY (LevelId) REFERENCES dbo.DistributorLevels(Id)
);
GO

/*-------------------- 佣金规则 --------------------*/
/* Scope: 1=全局 2=分类 3=产品 4=分销商专属；TargetId 在 Scope=1 时为 0
   CommissionType: 0=按订单金额百分比 1=固定金额（按订单计） */
IF OBJECT_ID(N'dbo.CommissionRules', N'U') IS NOT NULL DROP TABLE dbo.CommissionRules;
GO
CREATE TABLE dbo.CommissionRules
(
    Id             INT IDENTITY(1,1) NOT NULL,
    Name           NVARCHAR(100) NOT NULL,
    Scope          INT NOT NULL DEFAULT(1),
    TargetId       INT NOT NULL DEFAULT(0),
    DistributorId  INT NULL,
    CommissionType INT NOT NULL DEFAULT(0),
    CommissionValue DECIMAL(18,4) NOT NULL,
    MaxCommission  DECIMAL(18,2) NULL,
    Priority       INT NOT NULL DEFAULT(0),
    IsActive       BIT NOT NULL DEFAULT(1),
    EffectiveFrom  DATETIME NULL,
    EffectiveTo    DATETIME NULL,
    CreatedOn      DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_CommissionRules PRIMARY KEY CLUSTERED (Id)
);
GO

/*-------------------- 推荐关系 --------------------*/
/* 新客户通过推广码首次下单后建立绑定，一个客户只归属一个分销商 */
IF OBJECT_ID(N'dbo.Referrals', N'U') IS NOT NULL DROP TABLE dbo.Referrals;
GO
CREATE TABLE dbo.Referrals
(
    Id             INT IDENTITY(1,1) NOT NULL,
    DistributorId  INT NOT NULL,
    CustomerId     INT NOT NULL,
    FirstOrderId   INT NULL,
    TotalOrders    INT NOT NULL DEFAULT(0),
    TotalSales     DECIMAL(18,2) NOT NULL DEFAULT(0),
    TotalCommission DECIMAL(18,2) NOT NULL DEFAULT(0),
    CreatedOn      DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_Referrals PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Referrals_Customer UNIQUE (CustomerId),
    CONSTRAINT FK_Referrals_Distributor FOREIGN KEY (DistributorId) REFERENCES dbo.Distributors(Id),
    CONSTRAINT FK_Referrals_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id)
);
GO

/*-------------------- 佣金记录 --------------------*/
/* Status: 0=未生效（付款确认后生成，不可提现） 1=待提现（订单完成满等待期后到账） 2=已作废（订单未达完成状态） 3=已结算
   AvailableOn = 订单完成时间 + CommissionHoldDays（默认 10 天）；满期且订单仍为已完成时激活到账
   OrderId 唯一约束保证每个订单只生成一条佣金（幂等） */
IF OBJECT_ID(N'dbo.CommissionRecords', N'U') IS NOT NULL DROP TABLE dbo.CommissionRecords;
GO
CREATE TABLE dbo.CommissionRecords
(
    Id             INT IDENTITY(1,1) NOT NULL,
    OrderId        INT NOT NULL,
    DistributorId  INT NOT NULL,
    CustomerId     INT NULL,
    OrderAmount    DECIMAL(18,2) NOT NULL,
    RuleId         INT NULL,
    CommissionType INT NOT NULL DEFAULT(0),
    CommissionRate DECIMAL(5,4) NULL,
    CommissionAmount DECIMAL(18,2) NOT NULL,
    Status         INT NOT NULL DEFAULT(0),
    Remark         NVARCHAR(500) NULL,
    GeneratedOn    DATETIME NOT NULL DEFAULT(GETDATE()),
    ConfirmedOn    DATETIME NULL,
    SettledOn      DATETIME NULL,
    AvailableOn    DATETIME NULL,
    CONSTRAINT PK_CommissionRecords PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_CommissionRecords_Order UNIQUE (OrderId),
    CONSTRAINT FK_CommissionRecords_Order FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id),
    CONSTRAINT FK_CommissionRecords_Distributor FOREIGN KEY (DistributorId) REFERENCES dbo.Distributors(Id)
);
GO

/*-------------------- 提现申请 --------------------*/
/* Status: 0=待审核 3=审核通过·待打款(线下 PayPal 打款前) 1=已完成(管理员操作已打款后系统自动转) 2=已拒绝 */
IF OBJECT_ID(N'dbo.WithdrawalRequests', N'U') IS NOT NULL DROP TABLE dbo.WithdrawalRequests;
GO
CREATE TABLE dbo.WithdrawalRequests
(
    Id             INT IDENTITY(1,1) NOT NULL,
    DistributorId  INT NOT NULL,
    Amount         DECIMAL(18,2) NOT NULL,
    PaymentMethod  NVARCHAR(50) NOT NULL DEFAULT(N'WesternUnion'),
    PaymentAccount NVARCHAR(200) NULL,
    Remark         NVARCHAR(500) NULL,
    Status         INT NOT NULL DEFAULT(0),
    ReviewedBy     NVARCHAR(50) NULL,
    ReviewedOn     DATETIME NULL,
    ReviewRemark   NVARCHAR(500) NULL,
    PaidOn         DATETIME NULL,
    PaidBy         NVARCHAR(50) NULL,
    CreatedOn      DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_WithdrawalRequests PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_WithdrawalRequests_Distributor FOREIGN KEY (DistributorId) REFERENCES dbo.Distributors(Id)
);
GO

/* 订单表补充外键（分销相关表建成后再加） */
ALTER TABLE dbo.Orders WITH CHECK ADD CONSTRAINT FK_Orders_Customers
    FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id);
ALTER TABLE dbo.Orders WITH CHECK ADD CONSTRAINT FK_Orders_Distributors
    FOREIGN KEY (ReferrerDistributorId) REFERENCES dbo.Distributors(Id);
GO

/*-------------------- 索引 --------------------*/
CREATE INDEX IX_Categories_ParentId  ON dbo.Categories(ParentId);
CREATE INDEX IX_Categories_Slug      ON dbo.Categories(Slug);
CREATE INDEX IX_Products_CategoryId  ON dbo.Products(CategoryId);
CREATE INDEX IX_Products_Slug        ON dbo.Products(Slug);
CREATE INDEX IX_ProductImages_ProdId ON dbo.ProductImages(ProductId);
CREATE INDEX IX_Orders_Status        ON dbo.Orders(Status);
CREATE INDEX IX_Orders_Customer      ON dbo.Orders(CustomerId);
CREATE INDEX IX_Orders_Referrer      ON dbo.Orders(ReferrerDistributorId);
CREATE INDEX IX_PaymentRecords_Order ON dbo.PaymentRecords(OrderId);
CREATE INDEX IX_PaymentRecords_Verified ON dbo.PaymentRecords(IsVerified);
CREATE INDEX IX_OrderItems_Order    ON dbo.OrderItems(OrderId);
CREATE INDEX IX_Products_Active     ON dbo.Products(IsActive, CategoryId);
CREATE INDEX IX_Distributors_Level   ON dbo.Distributors(LevelId);
CREATE INDEX IX_Distributors_Status  ON dbo.Distributors(Status);
CREATE INDEX IX_Referrals_Distributor ON dbo.Referrals(DistributorId);
CREATE INDEX IX_CommissionRecords_Distributor ON dbo.CommissionRecords(DistributorId);
CREATE INDEX IX_CommissionRecords_Status ON dbo.CommissionRecords(Status);
CREATE INDEX IX_Withdrawals_Distributor ON dbo.WithdrawalRequests(DistributorId);
CREATE INDEX IX_Withdrawals_Status ON dbo.WithdrawalRequests(Status);
GO

/*=============================================================
 示例数据
=============================================================*/
SET IDENTITY_INSERT dbo.Categories ON;
INSERT INTO dbo.Categories (Id, ParentId, Name, Slug, Description, SortOrder, IsActive, MetaTitle, MetaDescription, MetaKeywords)
VALUES
 (1, NULL, N'消费电子', N'consumer-electronics', N'手机配件、智能设备等产品', 1, 1, N'Consumer Electronics Wholesale', N'Wholesale consumer electronics from China.', N'electronics,wholesale'),
 (2, NULL, N'家居用品', N'home-and-garden', N'家居装饰与日常用品', 2, 1, N'Home and Garden Products', N'Quality home and garden products supplier.', N'home,garden,household'),
 (3, 1,    N'手机配件', N'phone-accessories', N'保护壳、充电器、数据线', 1, 1, N'Phone Accessories', N'Wholesale phone accessories factory price.', N'phone,accessories,mobile');
SET IDENTITY_INSERT dbo.Categories OFF;
GO

SET IDENTITY_INSERT dbo.Products ON;
INSERT INTO dbo.Products
 (Id, CategoryId, Name, Slug, ModelNumber, ShortDescription, Description, Price, Stock, MainImage, VideoUrl, VideoProvider, IsFeatured, IsActive, MetaTitle, MetaDescription, MetaKeywords)
VALUES
 (1, 3, N'无线蓝牙耳机 Pro', N'wireless-bluetooth-earbuds-pro', N'BT-2026',
  N'降噪长续航蓝牙耳机，支持批发定制',
  N'<p>采用蓝牙 5.0 芯片，支持主动降噪，单次充电可使用 6 小时，配合充电盒可达 24 小时。</p><p>支持 OEM/ODM 定制，最小起订量 100 件。</p>',
  29.90, 500, N'/Content/images/products/earbuds-main.jpg', N'https://www.youtube.com/embed/dQw4w9WgXcQ', N'youtube',
  1, 1, N'Wireless Bluetooth Earbuds Pro - Wholesale', N'Factory price wireless bluetooth earbuds with noise cancellation.', N'bluetooth earbuds,wholesale,earphones'),
 (2, 2, N'不锈钢保温杯 500ml', N'stainless-steel-tumbler-500ml', N'TUM-500',
  N'真空保温 12 小时，可定制 Logo',
  N'<p>304 不锈钢材质，双层真空结构，保温 12 小时 / 保冷 24 小时。</p>',
  12.50, 1000, N'/Content/images/products/tumbler-main.jpg', NULL, NULL,
  1, 1, N'Stainless Steel Tumbler 500ml', N'Custom logo stainless steel vacuum tumbler wholesale.', N'tumbler,stainless steel,water bottle');
SET IDENTITY_INSERT dbo.Products OFF;
GO

INSERT INTO dbo.ProductImages (ProductId, ImageUrl, AltText, SortOrder) VALUES
 (1, N'/Content/images/products/earbuds-main.jpg',  N'Wireless Earbuds Front',  1),
 (1, N'/Content/images/products/earbuds-side.jpg',   N'Wireless Earbuds Side',   2),
 (1, N'/Content/images/products/earbuds-case.jpg',   N'Charging Case',           3),
 (2, N'/Content/images/products/tumbler-main.jpg',   N'Steel Tumbler',           1),
 (2, N'/Content/images/products/tumbler-lid.jpg',    N'Tumbler Lid',             2);
GO

-- 预置后台角色（RBAC 权限组，Permissions 为权限码逗号列表，* 表示全部权限）
INSERT INTO dbo.AdminRoles (Name, Code, Description, Permissions, IsSystem, IsActive) VALUES
 (N'超级管理员', N'superadmin', N'拥有后台全部功能与权限，可管理角色与管理员账号', N'*', 1, 1),
 (N'运营主管', N'operations', N'管理商品、订单、会员、分销与内容运营，不含管理员与角色管理',
  N'dashboard,orders,payments,reviews,inquiries,subscribers,products,categories,coupons,banners,media,currencies,members,memberlevels,distributors,commissionrules,commissions,withdrawals,auditlogs,changepassword', 1, 1),
 (N'财务专员', N'finance', N'核验西联汇款、审核佣金与提现、配置佣金规则与汇率',
  N'dashboard,orders,payments,commissionrules,commissions,withdrawals,currencies,changepassword', 1, 1),
 (N'客服专员', N'service', N'处理订单、评价、询价留言、邮件订阅与会员查询',
  N'dashboard,orders,reviews,inquiries,subscribers,members,changepassword', 1, 1),
 (N'商品编辑', N'editor', N'维护商品、分类、优惠券、轮播与图片素材',
  N'dashboard,products,categories,coupons,banners,media,changepassword', 1, 1);
GO

-- 后台账号 admin / leoLi2026!@#（PBKDF2 加盐哈希，符合密码复杂性策略：大小写字母+数字+特殊字符，长度≥8）
INSERT INTO dbo.Admins (Username, PasswordHash, DisplayName, RoleId) VALUES
 (N'admin', N'$PBKDF2$10000$qwpO7QT5Mq8gQrBVDn31IQ==$KD5ByTzVrCjU2dqn3L4eyHr6ha3GUyudX2rldkdZL00=', N'System Administrator',
  (SELECT TOP 1 Id FROM dbo.AdminRoles WHERE Code = N'superadmin'));
GO

/*=============================================================
 分销模块示例数据
=============================================================*/

/* 系统参数：所有佣金计算与提现门槛均可通过后台修改，无需改代码 */
INSERT INTO dbo.Settings (SettingKey, SettingValue, Description) VALUES
 (N'DefaultCommissionRate', N'0.05',   N'未命中任何规则时的默认佣金比例（0.05=5%）'),
 (N'MinWithdrawAmount',        N'100',    N'每次提现固定金额（美元，默认 100；可提现金额不足该金额不可申请）'),
 (N'WithdrawAmountPerRequest', N'100',    N'每次提现固定金额（美元，默认 100；须与 MinWithdrawAmount 一致）'),
 (N'WithdrawMonthlyLimit',     N'1',      N'每个自然月最多可申请提现次数（默认 1；已拒绝的申请不占用次数）'),
 (N'CommissionOnStatus',    N'2',      N'订单达到该状态时生成待生效佣金：2=确认收款；佣金须在订单完成满 10 天后到账可提现'),
 (N'CommissionHoldDays',    N'10',     N'订单完成后佣金到账等待天数（默认 10 天；满期且订单仍为已完成方可提现）'),
 (N'ReferralCookieDays',    N'30',     N'推广码在访客 Session/Cookie 中的有效天数'),
 (N'DistributorCodePrefix', N'TM',     N'分销推广码生成前缀');
GO

/* 分销等级：比例可由后台调整；升级条件按累计成单数与销售额自动判定 */
INSERT INTO dbo.DistributorLevels (Id, Name, CommissionRate, MinOrders, MinSalesAmount, SortOrder, Description) VALUES
 (1, N'普通分销商', 0.0500, 0,  0,    1, N'默认等级，佣金 5%'),
 (2, N'银牌分销商', 0.0700, 10, 1000, 2, N'累计 10 单且销售额满 1000 美元，佣金 7%'),
 (3, N'金牌分销商', 0.1000, 30, 5000, 3, N'累计 30 单且销售额满 5000 美元，佣金 10%');
GO

/* 佣金规则：优先级 数字越大越优先；命中顺序 专属>产品>分类>等级>全局默认 */
INSERT INTO dbo.CommissionRules
 (Name, Scope, TargetId, DistributorId, CommissionType, CommissionValue, MaxCommission, Priority, IsActive)
VALUES
 (N'全局默认 5%',      1, 0, NULL, 0, 0.0500, NULL,  0, 1),
 (N'家居用品分类 8%',  2, 2, NULL, 0, 0.0800, 200,  10, 1),
 (N'蓝牙耳机专属 6%',  3, 1, NULL, 0, 0.0600, 100,  20, 1),
 (N'老客户张三专属 9%',4, 0, 1,    0, 0.0900, NULL, 30, 1);
GO

/* 示例客户：老客户张三（分销商）+ 新客户李四（被推荐人） */
SET IDENTITY_INSERT dbo.Customers ON;
-- PasswordHash 为 Base64(UTF8("123456"))；分销中心登录密码即 123456（见交付说明）
INSERT INTO dbo.Customers (Id, Email, Name, Phone, Country, PasswordHash, IsActive)
VALUES
 (1, N'zhangsan@example.com', N'张三', N'+86-13800000001', N'China', N'MTIzNDU2', 1),
 (2, N'lisi@example.com',     N'李四', N'+86-13800000002', N'China', N'MTIzNDU2', 1);
SET IDENTITY_INSERT dbo.Customers OFF;
GO

/* 示例分销商：张三已审核通过，推广码 TMSAN001 */
SET IDENTITY_INSERT dbo.Distributors ON;
INSERT INTO dbo.Distributors
 (Id, CustomerId, Code, LevelId, Status, TotalSales, TotalOrders, TotalCommission, WithdrawnCommission, AppliedOn, ApprovedOn, ApprovedBy)
VALUES
 (1, 1, N'TMSAN001', 1, 1, 0, 0, 0, 0, GETDATE(), GETDATE(), N'admin');
SET IDENTITY_INSERT dbo.Distributors OFF;
GO

/* 示例推荐关系：李四由张三推荐 */
SET IDENTITY_INSERT dbo.Referrals ON;
INSERT INTO dbo.Referrals (Id, DistributorId, CustomerId, FirstOrderId, CreatedOn)
VALUES
 (1, 1, 2, NULL, GETDATE());
SET IDENTITY_INSERT dbo.Referrals OFF;
GO

PRINT N'TradeMall 数据库创建完成（含分销商模块）。';
GO
