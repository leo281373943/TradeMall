/*=============================================================
 后台安全与审计升级脚本（适用于 MS SQL Server 2008 R2）
 1. 管理员密码哈希列扩容至 NVARCHAR(256)（兼容 PBKDF2 长哈希）
 2. 默认管理员密码更新为 leoLi2026!@#（PBKDF2 加盐哈希，符合复杂性策略）
 3. 新建后台审计日志表 AdminAuditLogs 及索引
 幂等执行：可重复运行
=============================================================*/
SET NOCOUNT ON;
GO

IF COL_LENGTH(N'dbo.Admins', N'PasswordHash') < 256
BEGIN
    ALTER TABLE dbo.Admins ALTER COLUMN PasswordHash NVARCHAR(256) NOT NULL;
END
GO

UPDATE dbo.Admins
SET PasswordHash = N'$PBKDF2$10000$qwpO7QT5Mq8gQrBVDn31IQ==$KD5ByTzVrCjU2dqn3L4eyHr6ha3GUyudX2rldkdZL00='
WHERE Username = N'admin';
GO

IF OBJECT_ID(N'dbo.AdminAuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AdminAuditLogs
    (
        Id            INT IDENTITY(1,1) NOT NULL,
        AdminId       INT NULL,
        AdminUsername NVARCHAR(50) NULL,
        Module        NVARCHAR(50) NOT NULL DEFAULT(N'系统管理'),
        Action        NVARCHAR(80) NOT NULL,
        Method        NVARCHAR(10) NOT NULL DEFAULT(N'POST'),
        Target        NVARCHAR(120) NULL,
        Detail        NVARCHAR(1000) NULL,
        IpAddress     NVARCHAR(64) NULL,
        UserAgent     NVARCHAR(256) NULL,
        Result        NVARCHAR(20) NOT NULL DEFAULT(N'成功'),
        CreatedOn     DATETIME NOT NULL DEFAULT(GETDATE()),
        CONSTRAINT PK_AdminAuditLogs PRIMARY KEY CLUSTERED (Id)
    );
    CREATE INDEX IX_AdminAuditLogs_CreatedOn ON dbo.AdminAuditLogs (CreatedOn DESC);
    CREATE INDEX IX_AdminAuditLogs_AdminId ON dbo.AdminAuditLogs (AdminId, CreatedOn DESC);
    CREATE INDEX IX_AdminAuditLogs_Module ON dbo.AdminAuditLogs (Module, CreatedOn DESC);
END
GO
