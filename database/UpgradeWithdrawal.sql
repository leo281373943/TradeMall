/* ============================================================================
   TradeMall 分销商佣金提现规则升级脚本（幂等）
   ----------------------------------------------------------------------------
   新规则：
     1. 分销商账户佣金分为「可提现金额」与「未可用金额」：
        可提现金额 = 累计已到账佣金 - 已打款完成金额 - 在途申请占用（待审核 + 审核通过待打款）
        未可用金额 = 未生效佣金合计（订单完成未满等待期 / 付款确认后未完成的佣金）
     2. 提现固定每次 100 美元（WithdrawAmountPerRequest），可提现金额不足 100 美元不可申请。
     3. 每个自然月限申请一次（WithdrawMonthlyLimit）；被拒绝的申请不占用当月次数。
     4. 分销商须先设置收款 PayPal 账号（Distributors.PayPalAccount），提现统一通过 PayPal 线下打款。
     5. 提现状态流转：
        0 待审核 -> 管理员审核通过 -> 3 审核通过·待打款（金额锁定，尚未扣账）
        3 审核通过·待打款 -> 管理员线下 PayPal 打款后操作「已打款」
                          -> 系统自动转为 1 已完成（扣减已打款金额并结算对应佣金）
        0 待审核 / 3 审核通过·待打款 -> 管理员拒绝 -> 2 已拒绝（释放锁定）
   ============================================================================ */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

    /* 1. 分销商增加收款 PayPal 账号 */
    IF COL_LENGTH(N'dbo.Distributors', N'PayPalAccount') IS NULL
        ALTER TABLE dbo.Distributors ADD PayPalAccount NVARCHAR(200) NULL;

    /* 2. 提现申请增加打款完成记录字段 */
    IF COL_LENGTH(N'dbo.WithdrawalRequests', N'PaidOn') IS NULL
        ALTER TABLE dbo.WithdrawalRequests ADD PaidOn DATETIME NULL;
    IF COL_LENGTH(N'dbo.WithdrawalRequests', N'PaidBy') IS NULL
        ALTER TABLE dbo.WithdrawalRequests ADD PaidBy NVARCHAR(50) NULL;
GO

BEGIN TRAN;

    /* 3. 提现参数：每次固定 100 美元、每月限一次 */
    IF EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'MinWithdrawAmount')
        UPDATE dbo.Settings
           SET SettingValue = N'100',
               Description = N'每次提现固定金额（美元，默认 100；可提现金额不足该金额不可申请）',
               UpdatedOn = GETDATE()
         WHERE SettingKey = N'MinWithdrawAmount';
    ELSE
        INSERT INTO dbo.Settings (SettingKey, SettingValue, Description, UpdatedOn)
        VALUES (N'MinWithdrawAmount', N'100',
                N'每次提现固定金额（美元，默认 100；可提现金额不足该金额不可申请）', GETDATE());

    IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'WithdrawAmountPerRequest')
        INSERT INTO dbo.Settings (SettingKey, SettingValue, Description, UpdatedOn)
        VALUES (N'WithdrawAmountPerRequest', N'100',
                N'每次提现固定金额（美元，默认 100；须与 MinWithdrawAmount 一致）', GETDATE());
    ELSE
        UPDATE dbo.Settings
           SET Description = N'每次提现固定金额（美元，默认 100；须与 MinWithdrawAmount 一致）',
               UpdatedOn = GETDATE()
         WHERE SettingKey = N'WithdrawAmountPerRequest';

    IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'WithdrawMonthlyLimit')
        INSERT INTO dbo.Settings (SettingKey, SettingValue, Description, UpdatedOn)
        VALUES (N'WithdrawMonthlyLimit', N'1',
                N'每个自然月最多可申请提现次数（默认 1；已拒绝的申请不占用次数）', GETDATE());
    ELSE
        UPDATE dbo.Settings
           SET Description = N'每个自然月最多可申请提现次数（默认 1；已拒绝的申请不占用次数）',
               UpdatedOn = GETDATE()
         WHERE SettingKey = N'WithdrawMonthlyLimit';

    /* 4. 迁移既有「已打款」记录：语义升级为「已完成」，补打款时间与操作人 */
    UPDATE dbo.WithdrawalRequests
       SET PaidOn = ISNULL(PaidOn, ReviewedOn),
           PaidBy = ISNULL(PaidBy, ReviewedBy)
     WHERE Status = 1 AND (PaidOn IS NULL OR PaidBy IS NULL);

COMMIT TRAN;

SELECT 'Distributors.PayPalAccount' AS Item, COL_LENGTH(N'dbo.Distributors', N'PayPalAccount') AS Len
UNION ALL SELECT 'WithdrawalRequests.PaidOn', COL_LENGTH(N'dbo.WithdrawalRequests', N'PaidOn')
UNION ALL SELECT 'WithdrawalRequests.PaidBy', COL_LENGTH(N'dbo.WithdrawalRequests', N'PaidBy')
UNION ALL SELECT 'Settings.WithdrawAmountPerRequest', (SELECT SettingValue FROM dbo.Settings WHERE SettingKey = N'WithdrawAmountPerRequest')
UNION ALL SELECT 'Settings.WithdrawMonthlyLimit', (SELECT SettingValue FROM dbo.Settings WHERE SettingKey = N'WithdrawMonthlyLimit');
