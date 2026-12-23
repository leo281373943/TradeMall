/* ============================================================================
   TradeMall 佣金到账等待期升级脚本（幂等）
   ----------------------------------------------------------------------------
   新规则：
     1. 订单付款确认达到 CommissionOnStatus（默认 2=确认收款）时生成佣金记录，
        状态为 0=未生效（不可用），不计入分销商可提现佣金账。
     2. 订单进入 4=已完成 时记录 CompletedOn，佣金预计到账时间
        AvailableOn = CompletedOn + CommissionHoldDays（默认 10 天），状态仍为未生效。
     3. 到达 AvailableOn 且订单仍为已完成时，佣金自动激活为 1=待提现（可提现），
        写入 ConfirmedOn 并计入分销商与推荐关系的累计佣金。
     4. 订单最终未达完成状态即取消（5=已取消）时，佣金作废（2=已作废），
        若此前已到账则扣回累计佣金。
   参数 CommissionHoldDays 可在后台「佣金规则配置」中调整（默认 10 天）。
   ============================================================================ */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

    /* 1. Orders 增加订单完成时间 */
    IF COL_LENGTH(N'dbo.Orders', N'CompletedOn') IS NULL
        ALTER TABLE dbo.Orders ADD CompletedOn DATETIME NULL;

    /* 2. CommissionRecords 增加佣金预计到账时间 */
    IF COL_LENGTH(N'dbo.CommissionRecords', N'AvailableOn') IS NULL
        ALTER TABLE dbo.CommissionRecords ADD AvailableOn DATETIME NULL;
GO

BEGIN TRAN;

    /* 3. 更新计佣状态说明，并新增等待天数参数 */
    IF EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'CommissionOnStatus')
        UPDATE dbo.Settings
           SET Description = N'订单达到该状态时生成待生效佣金：2=确认收款；佣金须在订单完成满 10 天后到账可提现'
         WHERE SettingKey = N'CommissionOnStatus';

    IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'CommissionHoldDays')
        INSERT INTO dbo.Settings (SettingKey, SettingValue, Description, UpdatedOn)
        VALUES (N'CommissionHoldDays', N'10',
                N'订单完成后佣金到账等待天数（默认 10 天；满期且订单仍为已完成方可提现）', GETDATE());
    ELSE
        UPDATE dbo.Settings
           SET Description = N'订单完成后佣金到账等待天数（默认 10 天；满期且订单仍为已完成方可提现）',
               UpdatedOn = GETDATE()
         WHERE SettingKey = N'CommissionHoldDays';

    /* 4. 迁移既有佣金记录到新规则 */
    DECLARE @HoldDays INT = 10;
    SELECT @HoldDays = ISNULL(CAST(SettingValue AS INT), 10)
      FROM dbo.Settings WHERE SettingKey = N'CommissionHoldDays';
    IF @HoldDays < 0 SET @HoldDays = 0;

    /* 4.1 已完成订单补 CompletedOn（取最后更新时间） */
    UPDATE dbo.Orders
       SET CompletedOn = ISNULL(CompletedOn, UpdatedOn)
     WHERE Status = 4 AND CompletedOn IS NULL;

    /* 4.2 将原先已生成的「待提现」佣金按订单完成状态与等待期重新核定 */
    DECLARE @distId INT, @custId INT, @amount DECIMAL(18,2), @orderId INT, @status INT, @completedOn DATETIME;
    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT cr.DistributorId, cr.CustomerId, cr.CommissionAmount, cr.OrderId, o.Status, o.CompletedOn
          FROM dbo.CommissionRecords cr
          JOIN dbo.Orders o ON o.Id = cr.OrderId
         WHERE cr.Status = 1;
    OPEN cur;
    FETCH NEXT FROM cur INTO @distId, @custId, @amount, @orderId, @status, @completedOn;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF @status = 4 AND @completedOn IS NOT NULL
        BEGIN
            DECLARE @avail DATETIME = DATEADD(DAY, @HoldDays, @completedOn);
            IF @avail <= GETDATE()
            BEGIN
                /* 已完成且已满等待期：保持待提现，写入预计到账时间与实际到账时间 */
                UPDATE dbo.CommissionRecords
                   SET AvailableOn = @avail, ConfirmedOn = ISNULL(ConfirmedOn, @avail),
                       Remark = ISNULL(Remark, N'') + N'（订单完成满等待期已到账）'
                 WHERE OrderId = @orderId AND Status = 1;
            END
            ELSE
            BEGIN
                /* 已完成但未满等待期：转为未生效，扣回累计佣金 */
                UPDATE dbo.CommissionRecords
                   SET Status = 0, AvailableOn = @avail, ConfirmedOn = NULL
                 WHERE OrderId = @orderId AND Status = 1;
                UPDATE dbo.Distributors SET TotalCommission = TotalCommission - @amount WHERE Id = @distId;
                IF @custId IS NOT NULL
                    UPDATE dbo.Referrals SET TotalCommission = TotalCommission - @amount
                     WHERE DistributorId = @distId AND CustomerId = @custId;
            END
        END
        ELSE IF @status = 5
        BEGIN
            /* 已取消订单：佣金作废并扣回 */
            UPDATE dbo.CommissionRecords
               SET Status = 2, AvailableOn = NULL, ConfirmedOn = NULL,
                   Remark = N'订单未达完成状态，佣金作废'
             WHERE OrderId = @orderId AND Status = 1;
            UPDATE dbo.Distributors SET TotalCommission = TotalCommission - @amount WHERE Id = @distId;
            IF @custId IS NOT NULL
                UPDATE dbo.Referrals SET TotalCommission = TotalCommission - @amount
                 WHERE DistributorId = @distId AND CustomerId = @custId;
        END
        ELSE
        BEGIN
            /* 尚未完成（已确认收款/已发货）：转为未生效，扣回累计佣金 */
            UPDATE dbo.CommissionRecords
               SET Status = 0, AvailableOn = NULL, ConfirmedOn = NULL
             WHERE OrderId = @orderId AND Status = 1;
            UPDATE dbo.Distributors SET TotalCommission = TotalCommission - @amount WHERE Id = @distId;
            IF @custId IS NOT NULL
                UPDATE dbo.Referrals SET TotalCommission = TotalCommission - @amount
                 WHERE DistributorId = @distId AND CustomerId = @custId;
        END
        FETCH NEXT FROM cur INTO @distId, @custId, @amount, @orderId, @status, @completedOn;
    END
    CLOSE cur;
    DEALLOCATE cur;

    /* 4.3 未完成订单的未生效佣金补齐可用时间（订单完成时由业务层写入） */
    UPDATE cr
       SET AvailableOn = DATEADD(DAY, @HoldDays, o.CompletedOn)
      FROM dbo.CommissionRecords cr
      JOIN dbo.Orders o ON o.Id = cr.OrderId
     WHERE cr.Status = 0 AND cr.AvailableOn IS NULL AND o.Status = 4 AND o.CompletedOn IS NOT NULL;

COMMIT TRAN;

SELECT 'Orders.CompletedOn' AS Item, COL_LENGTH(N'dbo.Orders', N'CompletedOn') AS Len
UNION ALL SELECT 'CommissionRecords.AvailableOn', COL_LENGTH(N'dbo.CommissionRecords', N'AvailableOn')
UNION ALL SELECT 'Settings.CommissionHoldDays', (SELECT CAST(SettingValue AS INT) FROM dbo.Settings WHERE SettingKey = N'CommissionHoldDays');
