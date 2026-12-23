/* ============================================================================
   TradeMall 升级脚本：商品评价图片
   兼容 MS SQL Server 2008 R2，幂等执行。
     1) ProductReviews 新增 Images 列，保存 1~5 张评价图片 URL（逗号分隔）
     2) 图片统一存放于 /Content/uploads/reviews/yyyyMM/，数据库仅保存站内相对路径
   ============================================================================ */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH(N'dbo.ProductReviews', N'Images') IS NULL
BEGIN
    ALTER TABLE dbo.ProductReviews ADD Images NVARCHAR(1000) NULL;
END
GO
