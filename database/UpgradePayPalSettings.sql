/*=============================================================
  PayPal 收款参数设置升级脚本（幂等，兼容 MS SQL Server 2008 R2）
  将 PayPal 商户收款邮箱与运行环境迁入 dbo.Settings，支持后台配置
  执行顺序：TradeMall.sql -> UpgradePayPal.sql -> UpgradeAdminRole.sql -> 本脚本
=============================================================*/
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Settings', N'U') IS NULL
BEGIN
    RAISERROR(N'Settings 表不存在，请先执行 TradeMall.sql', 16, 1);
    RETURN;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'PayPalBusiness')
    INSERT INTO dbo.Settings (SettingKey, SettingValue, Description)
    VALUES (N'PayPalBusiness', N'business@example.com', N'PayPal 商户收款邮箱（Business 账户，后台支付设置可修改）');
ELSE
    UPDATE dbo.Settings SET Description = N'PayPal 商户收款邮箱（Business 账户，后台支付设置可修改）'
    WHERE SettingKey = N'PayPalBusiness';
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'PayPalMode')
    INSERT INTO dbo.Settings (SettingKey, SettingValue, Description)
    VALUES (N'PayPalMode', N'sandbox', N'PayPal 运行环境：sandbox=沙箱测试，live=正式收款（后台支付设置可修改）');
ELSE
    UPDATE dbo.Settings SET Description = N'PayPal 运行环境：sandbox=沙箱测试，live=正式收款（后台支付设置可修改）'
    WHERE SettingKey = N'PayPalMode';
GO

-- 为已预置的运营主管 / 财务专员补充支付设置权限（幂等）
IF OBJECT_ID(N'dbo.AdminRoles', N'U') IS NOT NULL
BEGIN
    UPDATE dbo.AdminRoles
    SET Permissions = CASE
        WHEN Permissions IS NULL OR Permissions = N'' THEN N'paymentsettings'
        ELSE Permissions + N',paymentsettings' END
    WHERE Code IN (N'operations', N'finance')
      AND Permissions <> N'*'
      AND CHARINDEX(N'paymentsettings', Permissions) = 0;
END
GO

SELECT SettingKey, SettingValue FROM dbo.Settings WHERE SettingKey LIKE N'PayPal%';
