/*=============================================================
  PayPal 标准支付升级脚本（幂等，兼容 MS SQL Server 2008 R2）
  扩展 PaymentRecords 以同时承载 Western Union 与 PayPal 支付记录
=============================================================*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.PaymentRecords', N'U') IS NULL
BEGIN
    RAISERROR(N'PaymentRecords 表不存在，请先执行 TradeMall.sql', 16, 1);
    RETURN;
END
GO

-- 0. PayPal 记录不含 MTCN / 汇款人，放宽两列为空（需先移除依赖 Mtcn 的唯一索引，再重建）
IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PaymentRecords') AND name = N'UX_PaymentRecords_Mtcn')
    DROP INDEX UX_PaymentRecords_Mtcn ON dbo.PaymentRecords;
GO
ALTER TABLE dbo.PaymentRecords ALTER COLUMN Mtcn NVARCHAR(50) NULL;
GO
ALTER TABLE dbo.PaymentRecords ALTER COLUMN SenderName NVARCHAR(100) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PaymentRecords') AND name = N'UX_PaymentRecords_Mtcn')
    CREATE UNIQUE NONCLUSTERED INDEX UX_PaymentRecords_Mtcn
        ON dbo.PaymentRecords (Mtcn)
        WHERE Mtcn IS NOT NULL AND Mtcn <> N'';
GO

-- 1. 支付方式（WesternUnion / PayPal）
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.PaymentRecords') AND name = N'PaymentMethod')
    ALTER TABLE dbo.PaymentRecords ADD PaymentMethod NVARCHAR(30) NOT NULL DEFAULT(N'WesternUnion');
GO

-- 2. PayPal 交易流水号（txn_id），用于幂等去重
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.PaymentRecords') AND name = N'TransactionId')
    ALTER TABLE dbo.PaymentRecords ADD TransactionId NVARCHAR(100) NULL;
GO

-- 3. PayPal 付款人邮箱（payer_email）
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.PaymentRecords') AND name = N'PayerEmail')
    ALTER TABLE dbo.PaymentRecords ADD PayerEmail NVARCHAR(200) NULL;
GO

-- 4. PayPal 支付状态（payment_status，如 Completed / Pending）
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.PaymentRecords') AND name = N'PaymentStatus')
    ALTER TABLE dbo.PaymentRecords ADD PaymentStatus NVARCHAR(40) NULL;
GO

-- 5. 支付币种（mc_currency）
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.PaymentRecords') AND name = N'CurrencyCode')
    ALTER TABLE dbo.PaymentRecords ADD CurrencyCode NVARCHAR(10) NULL;
GO

-- 6. 历史记录统一标记为西联汇款
UPDATE dbo.PaymentRecords SET PaymentMethod = N'WesternUnion'
WHERE PaymentMethod IS NULL OR PaymentMethod = N'';
GO

-- 7. 唯一索引：同一笔 PayPal 交易只允许入账一次（过滤索引，SQL Server 2008 支持）
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PaymentRecords') AND name = N'UQ_PaymentRecords_TransactionId')
    CREATE UNIQUE INDEX UQ_PaymentRecords_TransactionId
        ON dbo.PaymentRecords (TransactionId)
        WHERE TransactionId IS NOT NULL;
GO

-- 8. 查询加速索引：按交易号检索
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PaymentRecords') AND name = N'IX_PaymentRecords_Method')
    CREATE INDEX IX_PaymentRecords_Method ON dbo.PaymentRecords (PaymentMethod, IsVerified, CreatedOn DESC);
GO
