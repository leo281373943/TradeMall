/*=============================================================
 后台管理员角色与权限（RBAC）升级脚本（适用于 MS SQL Server 2008 R2）
 1. 新建 AdminRoles 角色表，预置超级管理员/运营主管/财务专员/客服专员/商品编辑
 2. Admins 增加 RoleId、LastLoginOn、LastLoginIp 列并关联默认角色
 3. 幂等执行：可重复运行，不覆盖已有自定义角色与管理员角色分配
=============================================================*/
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.AdminRoles', N'U') IS NULL
BEGIN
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
END
GO

IF COL_LENGTH(N'dbo.Admins', N'RoleId') IS NULL
BEGIN
    ALTER TABLE dbo.Admins ADD RoleId INT NULL;
END
GO

IF COL_LENGTH(N'dbo.Admins', N'LastLoginOn') IS NULL
BEGIN
    ALTER TABLE dbo.Admins ADD LastLoginOn DATETIME NULL;
END
GO

IF COL_LENGTH(N'dbo.Admins', N'LastLoginIp') IS NULL
BEGIN
    ALTER TABLE dbo.Admins ADD LastLoginIp NVARCHAR(64) NULL;
END
GO

/*-------------------- 预置角色 --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.AdminRoles WHERE Code = N'superadmin')
    INSERT INTO dbo.AdminRoles (Name, Code, Description, Permissions, IsSystem, IsActive)
    VALUES (N'超级管理员', N'superadmin', N'拥有后台全部功能与权限，可管理角色与管理员账号', N'*', 1, 1);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AdminRoles WHERE Code = N'operations')
    INSERT INTO dbo.AdminRoles (Name, Code, Description, Permissions, IsSystem, IsActive)
    VALUES (N'运营主管', N'operations', N'管理商品、订单、会员、分销与内容运营，不含管理员与角色管理',
        N'dashboard,orders,payments,reviews,inquiries,subscribers,products,categories,coupons,banners,media,currencies,members,memberlevels,distributors,commissionrules,commissions,withdrawals,auditlogs,changepassword', 1, 1);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AdminRoles WHERE Code = N'finance')
    INSERT INTO dbo.AdminRoles (Name, Code, Description, Permissions, IsSystem, IsActive)
    VALUES (N'财务专员', N'finance', N'核验西联汇款、审核佣金与提现、配置佣金规则与汇率',
        N'dashboard,orders,payments,commissionrules,commissions,withdrawals,currencies,changepassword', 1, 1);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AdminRoles WHERE Code = N'service')
    INSERT INTO dbo.AdminRoles (Name, Code, Description, Permissions, IsSystem, IsActive)
    VALUES (N'客服专员', N'service', N'处理订单、评价、询价留言、邮件订阅与会员查询',
        N'dashboard,orders,reviews,inquiries,subscribers,members,changepassword', 1, 1);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AdminRoles WHERE Code = N'editor')
    INSERT INTO dbo.AdminRoles (Name, Code, Description, Permissions, IsSystem, IsActive)
    VALUES (N'商品编辑', N'editor', N'维护商品、分类、优惠券、轮播与图片素材',
        N'dashboard,products,categories,coupons,banners,media,changepassword', 1, 1);
GO

/*-------------------- 现有管理员关联默认角色 --------------------*/
UPDATE dbo.Admins
SET RoleId = (SELECT TOP 1 Id FROM dbo.AdminRoles WHERE Code = N'superadmin')
WHERE RoleId IS NULL
   OR NOT EXISTS (SELECT 1 FROM dbo.AdminRoles r WHERE r.Id = dbo.Admins.RoleId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Admins_AdminRoles')
BEGIN
    ALTER TABLE dbo.Admins WITH CHECK ADD CONSTRAINT FK_Admins_AdminRoles
        FOREIGN KEY (RoleId) REFERENCES dbo.AdminRoles (Id);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Admins_RoleId' AND object_id = OBJECT_ID(N'dbo.Admins'))
BEGIN
    CREATE INDEX IX_Admins_RoleId ON dbo.Admins (RoleId);
END
GO

SELECT Id, Name, Code, Permissions, IsSystem, IsActive FROM dbo.AdminRoles ORDER BY Id;
SELECT Id, Username, RoleId, IsActive FROM dbo.Admins ORDER BY Id;
