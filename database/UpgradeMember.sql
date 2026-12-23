/*=============================================================
 TradeMall 会员模块增量升级脚本
 目标服务器: Microsoft SQL Server 2008 R2
 说明: 在现有 TradeMall 库上增量添加会员等级、积分、地址簿；
       可重复执行（幂等），不清理任何现有业务数据。
=============================================================*/
USE TradeMall;
GO
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

/*-------------------- 1. 客户表扩展会员字段 --------------------*/
IF COL_LENGTH(N'dbo.Customers', N'LevelId') IS NULL
    ALTER TABLE dbo.Customers ADD LevelId INT NOT NULL DEFAULT(1);
GO
IF COL_LENGTH(N'dbo.Customers', N'PointsBalance') IS NULL
    ALTER TABLE dbo.Customers ADD PointsBalance INT NOT NULL DEFAULT(0);
GO
IF COL_LENGTH(N'dbo.Customers', N'TotalSpent') IS NULL
    ALTER TABLE dbo.Customers ADD TotalSpent DECIMAL(18,2) NOT NULL DEFAULT(0);
GO

/*-------------------- 2. 会员等级配置表 --------------------*/
IF OBJECT_ID(N'dbo.MemberLevels', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MemberLevels
    (
        Id            INT IDENTITY(1,1) NOT NULL,
        Name          NVARCHAR(60) NOT NULL,
        MinSpent      DECIMAL(18,2) NOT NULL DEFAULT(0),   -- 累计消费门槛（美元）
        DiscountRate  DECIMAL(5,4) NOT NULL DEFAULT(0),    -- 订单折扣比例，如 0.0500=5%
        PointsRate    DECIMAL(5,2) NOT NULL DEFAULT(1),    -- 每消费 1 美元获得积分
        SortOrder     INT NOT NULL DEFAULT(0),
        Description   NVARCHAR(300) NULL,
        IsActive      BIT NOT NULL DEFAULT(1),
        CreatedOn     DATETIME NOT NULL DEFAULT(GETDATE()),
        CONSTRAINT PK_MemberLevels PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.MemberLevels)
BEGIN
    INSERT INTO dbo.MemberLevels (Name, MinSpent, DiscountRate, PointsRate, SortOrder, Description, IsActive)
    VALUES
     (N'普通会员',   0,    0.0000, 1.00, 1, N'注册即成为普通会员，每消费 1 美元积 1 分', 1),
     (N'银卡会员',   200,  0.0200, 1.50, 2, N'累计消费满 200 美元，享 2% 会员折扣与 1.5 倍积分', 1),
     (N'金卡会员',   1000, 0.0500, 2.00, 3, N'累计消费满 1000 美元，享 5% 会员折扣与 2 倍积分', 1),
     (N'钻石会员',   5000, 0.0800, 3.00, 4, N'累计消费满 5000 美元，享 8% 会员折扣与 3 倍积分', 1);
END
GO

/*-------------------- 3. 会员收货地址簿 --------------------*/
IF OBJECT_ID(N'dbo.CustomerAddresses', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerAddresses
    (
        Id           INT IDENTITY(1,1) NOT NULL,
        CustomerId   INT NOT NULL,
        ReceiverName NVARCHAR(100) NOT NULL,
        Phone        NVARCHAR(50) NULL,
        Country      NVARCHAR(100) NOT NULL,
        Address      NVARCHAR(300) NOT NULL,
        City         NVARCHAR(100) NULL,
        ZipCode      NVARCHAR(30) NULL,
        IsDefault    BIT NOT NULL DEFAULT(0),
        CreatedOn    DATETIME NOT NULL DEFAULT(GETDATE()),
        CONSTRAINT PK_CustomerAddresses PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CustomerAddresses_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id) ON DELETE CASCADE
    );
END
GO
IF OBJECT_ID(N'dbo.IX_CustomerAddresses_Customer', N'IX') IS NULL
    CREATE INDEX IX_CustomerAddresses_Customer ON dbo.CustomerAddresses(CustomerId);
GO

/*-------------------- 4. 会员积分流水 --------------------*/
IF OBJECT_ID(N'dbo.MemberPoints', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MemberPoints
    (
        Id             INT IDENTITY(1,1) NOT NULL,
        CustomerId     INT NOT NULL,
        ChangeAmount   INT NOT NULL,                 -- 正数为获得，负数为扣减/兑换
        BalanceAfter   INT NOT NULL DEFAULT(0),
        Type           INT NOT NULL DEFAULT(1),      -- 1=消费获得 2=兑换优惠券 3=后台调整 4=订单取消扣回
        RelatedOrderNo NVARCHAR(50) NULL,
        Remark         NVARCHAR(300) NULL,
        CreatedOn      DATETIME NOT NULL DEFAULT(GETDATE()),
        CONSTRAINT PK_MemberPoints PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MemberPoints_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id) ON DELETE CASCADE
    );
END
GO
IF OBJECT_ID(N'dbo.IX_MemberPoints_Customer', N'IX') IS NULL
    CREATE INDEX IX_MemberPoints_Customer ON dbo.MemberPoints(CustomerId, Id DESC);
GO
IF OBJECT_ID(N'dbo.IX_MemberPoints_Order', N'IX') IS NULL
    CREATE INDEX IX_MemberPoints_Order ON dbo.MemberPoints(RelatedOrderNo, Type);
GO

/*-------------------- 5. 会员系统参数 --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'PointsPerDollar')
    INSERT INTO dbo.Settings (SettingKey, SettingValue, Description)
    VALUES (N'PointsPerDollar', N'1', N'会员消费积分倍率基准（1 美元对应积分，实际按会员等级 PointsRate 计算）');
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'PointsRedeemCost')
    INSERT INTO dbo.Settings (SettingKey, SettingValue, Description)
    VALUES (N'PointsRedeemCost', N'500', N'积分兑换 5 美元优惠券所需积分');
GO

/*-------------------- 6. 已有客户初始化等级 --------------------*/
UPDATE dbo.Customers SET LevelId = 1 WHERE LevelId IS NULL OR LevelId <= 0;
GO

PRINT N'会员模块升级完成（会员等级、积分流水、收货地址簿）。';
GO
