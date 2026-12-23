-- ============================================================
-- 安全加固数据库升级（幂等，可重复执行）
-- 1. PaymentRecords 增加 VerifiedBy 核验人留痕
-- 2. MTCN 唯一索引，防止同一西联汇款单号被重复提交/核验
-- 3. 密码哈希列扩容，兼容 PBKDF2 长哈希
-- ============================================================
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'PaymentRecords' AND COLUMN_NAME = 'VerifiedBy')
BEGIN
    ALTER TABLE dbo.PaymentRecords ADD VerifiedBy NVARCHAR(100) NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PaymentRecords_Mtcn')
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_PaymentRecords_Mtcn
        ON dbo.PaymentRecords (Mtcn)
        WHERE Mtcn IS NOT NULL AND Mtcn <> '';
END
GO

IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
           WHERE TABLE_NAME = 'Customers' AND COLUMN_NAME = 'PasswordHash'
             AND DATA_TYPE = 'nvarchar' AND CHARACTER_MAXIMUM_LENGTH < 256)
BEGIN
    ALTER TABLE dbo.Customers ALTER COLUMN PasswordHash NVARCHAR(256) NULL;
END
GO

IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
           WHERE TABLE_NAME = 'Admins' AND COLUMN_NAME = 'PasswordHash'
             AND DATA_TYPE = 'nvarchar' AND CHARACTER_MAXIMUM_LENGTH < 256)
BEGIN
    ALTER TABLE dbo.Admins ALTER COLUMN PasswordHash NVARCHAR(256) NULL;
END
GO

PRINT 'SecurityUpgrade completed.';
GO
