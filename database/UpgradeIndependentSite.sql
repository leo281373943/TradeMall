/*=============================================================
 TradeMall Independent-Site Upgrade Script
 Target: Microsoft SQL Server 2008 R2
 Adds: reviews, specs, wishlist, coupons, banners, shipping,
       inquiries, newsletter + wholesale/checkout columns + rich demo data
 Idempotent: safe to re-run
=============================================================*/
USE TradeMall;
GO

/*-------------------- 1. Extend Products --------------------*/
IF COL_LENGTH('dbo.Products', 'Moq') IS NULL
    ALTER TABLE dbo.Products ADD Moq INT NOT NULL DEFAULT(1);
IF COL_LENGTH('dbo.Products', 'SalePrice') IS NULL
    ALTER TABLE dbo.Products ADD SalePrice DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.Products', 'SoldCount') IS NULL
    ALTER TABLE dbo.Products ADD SoldCount INT NOT NULL DEFAULT(0);
IF COL_LENGTH('dbo.Products', 'ViewCount') IS NULL
    ALTER TABLE dbo.Products ADD ViewCount INT NOT NULL DEFAULT(0);
IF COL_LENGTH('dbo.Products', 'Tags') IS NULL
    ALTER TABLE dbo.Products ADD Tags NVARCHAR(200) NULL;
IF COL_LENGTH('dbo.Products', 'Weight') IS NULL
    ALTER TABLE dbo.Products ADD Weight DECIMAL(18,2) NOT NULL DEFAULT(0.5);
GO

/*-------------------- 2. Extend Orders --------------------*/
IF COL_LENGTH('dbo.Orders', 'SubtotalAmount') IS NULL
    ALTER TABLE dbo.Orders ADD SubtotalAmount DECIMAL(18,2) NOT NULL DEFAULT(0);
IF COL_LENGTH('dbo.Orders', 'DiscountAmount') IS NULL
    ALTER TABLE dbo.Orders ADD DiscountAmount DECIMAL(18,2) NOT NULL DEFAULT(0);
IF COL_LENGTH('dbo.Orders', 'ShippingFee') IS NULL
    ALTER TABLE dbo.Orders ADD ShippingFee DECIMAL(18,2) NOT NULL DEFAULT(0);
IF COL_LENGTH('dbo.Orders', 'ShippingMethod') IS NULL
    ALTER TABLE dbo.Orders ADD ShippingMethod NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Orders', 'CouponCode') IS NULL
    ALTER TABLE dbo.Orders ADD CouponCode NVARCHAR(50) NULL;
GO

/*-------------------- 3. New tables --------------------*/
IF OBJECT_ID(N'dbo.ProductReviews', N'U') IS NULL
CREATE TABLE dbo.ProductReviews
(
    Id                 INT IDENTITY(1,1) NOT NULL,
    ProductId          INT NOT NULL,
    CustomerName       NVARCHAR(100) NOT NULL,
    CustomerEmail      NVARCHAR(200) NULL,
    Rating             INT NOT NULL,
    Title              NVARCHAR(200) NULL,
    Content            NVARCHAR(2000) NOT NULL,
    Images             NVARCHAR(1000) NULL,
    IsVerifiedPurchase BIT NOT NULL DEFAULT(0),
    Status             INT NOT NULL DEFAULT(1),   -- 0 Pending, 1 Approved, 2 Rejected
    CreatedOn          DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_ProductReviews PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Reviews_Product FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE
);
GO

IF OBJECT_ID(N'dbo.ProductSpecs', N'U') IS NULL
CREATE TABLE dbo.ProductSpecs
(
    Id        INT IDENTITY(1,1) NOT NULL,
    ProductId INT NOT NULL,
    SpecName  NVARCHAR(100) NOT NULL,
    SpecValue NVARCHAR(300) NOT NULL,
    SortOrder INT NOT NULL DEFAULT(0),
    CONSTRAINT PK_ProductSpecs PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Specs_Product FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE
);
GO

IF OBJECT_ID(N'dbo.WishlistItems', N'U') IS NULL
CREATE TABLE dbo.WishlistItems
(
    Id         INT IDENTITY(1,1) NOT NULL,
    CustomerId INT NULL,
    SessionId  NVARCHAR(100) NULL,
    ProductId  INT NOT NULL,
    CreatedOn  DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_WishlistItems PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Wishlist_Product FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE
);
GO

IF OBJECT_ID(N'dbo.Coupons', N'U') IS NULL
CREATE TABLE dbo.Coupons
(
    Id              INT IDENTITY(1,1) NOT NULL,
    Code            NVARCHAR(50) NOT NULL,
    Description     NVARCHAR(300) NULL,
    DiscountType    INT NOT NULL DEFAULT(0),   -- 0 Percentage, 1 Fixed amount
    Value           DECIMAL(18,2) NOT NULL,
    MinOrderAmount  DECIMAL(18,2) NOT NULL DEFAULT(0),
    MaxUses         INT NOT NULL DEFAULT(0),   -- 0 = unlimited
    UsedCount       INT NOT NULL DEFAULT(0),
    ValidFrom       DATETIME NULL,
    ValidTo         DATETIME NULL,
    IsActive        BIT NOT NULL DEFAULT(1),
    CreatedOn       DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_Coupons PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Coupons_Code UNIQUE (Code)
);
GO

IF OBJECT_ID(N'dbo.Banners', N'U') IS NULL
CREATE TABLE dbo.Banners
(
    Id          INT IDENTITY(1,1) NOT NULL,
    Title       NVARCHAR(200) NOT NULL,
    Subtitle    NVARCHAR(500) NULL,
    ButtonText  NVARCHAR(100) NULL,
    ButtonUrl   NVARCHAR(300) NULL,
    ImageUrl    NVARCHAR(300) NULL,
    SortOrder   INT NOT NULL DEFAULT(0),
    IsActive    BIT NOT NULL DEFAULT(1),
    CONSTRAINT PK_Banners PRIMARY KEY CLUSTERED (Id)
);
GO

IF OBJECT_ID(N'dbo.ShippingMethods', N'U') IS NULL
CREATE TABLE dbo.ShippingMethods
(
    Id              INT IDENTITY(1,1) NOT NULL,
    Name            NVARCHAR(100) NOT NULL,
    Code            NVARCHAR(50) NOT NULL,
    BaseFee         DECIMAL(18,2) NOT NULL DEFAULT(0),
    PerKgFee        DECIMAL(18,2) NOT NULL DEFAULT(0),
    FreeThreshold   DECIMAL(18,2) NULL,
    EstimatedDays   NVARCHAR(100) NULL,
    SortOrder       INT NOT NULL DEFAULT(0),
    IsActive        BIT NOT NULL DEFAULT(1),
    CONSTRAINT PK_ShippingMethods PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Shipping_Code UNIQUE (Code)
);
GO

IF OBJECT_ID(N'dbo.Inquiries', N'U') IS NULL
CREATE TABLE dbo.Inquiries
(
    Id        INT IDENTITY(1,1) NOT NULL,
    Name      NVARCHAR(100) NOT NULL,
    Email     NVARCHAR(200) NOT NULL,
    Country   NVARCHAR(100) NULL,
    Subject   NVARCHAR(200) NULL,
    Message   NVARCHAR(2000) NOT NULL,
    Status    INT NOT NULL DEFAULT(0),   -- 0 New, 1 Replied
    CreatedOn DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_Inquiries PRIMARY KEY CLUSTERED (Id)
);
GO

IF OBJECT_ID(N'dbo.NewsletterSubscribers', N'U') IS NULL
CREATE TABLE dbo.NewsletterSubscribers
(
    Id        INT IDENTITY(1,1) NOT NULL,
    Email     NVARCHAR(200) NOT NULL,
    CreatedOn DATETIME NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_Newsletter PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Newsletter_Email UNIQUE (Email)
);
GO

/*-------------------- 4. Indexes --------------------*/
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Reviews_Product')
    CREATE INDEX IX_Reviews_Product ON dbo.ProductReviews(ProductId, Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Specs_Product')
    CREATE INDEX IX_Specs_Product ON dbo.ProductSpecs(ProductId, SortOrder);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Wishlist_Customer')
    CREATE INDEX IX_Wishlist_Customer ON dbo.WishlistItems(CustomerId, ProductId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Wishlist_Session')
    CREATE INDEX IX_Wishlist_Session ON dbo.WishlistItems(SessionId, ProductId);
GO

/*-------------------- 5. Demo categories (English) --------------------*/
UPDATE dbo.Categories SET Name = N'Consumer Electronics', Slug = N'consumer-electronics', SortOrder = 1 WHERE Id = 1;
UPDATE dbo.Categories SET Name = N'Home & Garden', Slug = N'home-and-garden', SortOrder = 2 WHERE Id = 2;
UPDATE dbo.Categories SET Name = N'Phone Accessories', Slug = N'phone-accessories', SortOrder = 3 WHERE Id = 3;

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Slug = N'outdoor-travel')
    INSERT INTO dbo.Categories (ParentId, Name, Slug, Description, SortOrder, IsActive, MetaTitle, MetaDescription, MetaKeywords)
    VALUES (NULL, N'Outdoor & Travel', N'outdoor-travel', N'Portable gear for travel and outdoor life.', 4, 1, N'Outdoor & Travel', N'Wholesale outdoor and travel essentials.', N'outdoor,travel,wholesale');
IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Slug = N'kitchen-dining')
    INSERT INTO dbo.Categories (ParentId, Name, Slug, Description, SortOrder, IsActive, MetaTitle, MetaDescription, MetaKeywords)
    VALUES (2, N'Kitchen & Dining', N'kitchen-dining', N'Everyday drinkware and kitchenware.', 5, 1, N'Kitchen & Dining', N'Wholesale kitchen and dining products.', N'kitchen,dining,drinkware');
IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Slug = N'smart-wearables')
    INSERT INTO dbo.Categories (ParentId, Name, Slug, Description, SortOrder, IsActive, MetaTitle, MetaDescription, MetaKeywords)
    VALUES (1, N'Smart Wearables', N'smart-wearables', N'Smart watches and fitness wearables.', 6, 1, N'Smart Wearables', N'Wholesale smart wearables.', N'smart watch,wearables');
GO

/*-------------------- 6. Demo products (English catalog) --------------------*/
/* Rebuild catalog only when no orders exist (keeps foreign keys intact) */
IF NOT EXISTS (SELECT 1 FROM dbo.OrderItems)
BEGIN
    DELETE FROM dbo.ProductImages;
    DELETE FROM dbo.Products;
    DBCC CHECKIDENT('dbo.Products', RESEED, 0);

    INSERT INTO dbo.Products
        (CategoryId, Name, Slug, ModelNumber, ShortDescription, Description, Price, SalePrice, Stock, Moq, SoldCount, ViewCount, Tags, Weight,
         MainImage, VideoUrl, VideoProvider, IsFeatured, IsActive, MetaTitle, MetaDescription, MetaKeywords, CreatedOn)
    VALUES
    (3, N'Wireless Bluetooth Earbuds Pro', N'wireless-bluetooth-earbuds-pro', N'TWS-909',
        N'Active noise cancelling TWS earbuds with 24h playtime and pocket charging case.',
        N'<p>Premium true wireless stereo earbuds engineered for clear calls and deep bass. Bluetooth 5.3, IPX5 water resistance, touch controls and a compact USB-C charging case.</p><ul><li>Active Noise Cancellation (ANC)</li><li>Up to 24 hours total playtime</li><li>Bluetooth 5.3 fast pairing</li><li>USB-C quick charge</li></ul>',
        29.90, 24.90, 320, 10, 1280, 8420, N'Hot,Sale', 0.25,
        N'/Content/images/products/earbuds-main.jpg', N'https://www.youtube.com/embed/dQw4w9WgXcQ', N'youtube', 1, 1,
        N'Wireless Bluetooth Earbuds Pro - Factory Wholesale', N'ANC TWS earbuds wholesale from China. Factory price, worldwide shipping.',
        N'bluetooth earbuds,tws,anc,wholesale', GETDATE()),

    (5, N'Stainless Steel Tumbler 500ml', N'stainless-steel-tumbler-500ml', N'TMB-500',
        N'Double-wall vacuum insulated tumbler, 12h hot / 24h cold, BPA-free flip lid.',
        N'<p>18/8 food-grade stainless steel tumbler with double-wall vacuum insulation. Keeps drinks hot for 12 hours or cold for 24 hours. Splash-proof flip lid with silicone sealing ring fits most car cup holders.</p><ul><li>500ml / 17oz capacity</li><li>18/8 stainless steel, BPA free</li><li>Leak-proof flip lid</li><li>Custom logo available for bulk orders</li></ul>',
        12.50, 9.90, 650, 20, 2640, 5210, N'Hot,Sale', 0.42,
        N'/Content/images/products/tumbler-main.jpg', NULL, NULL, 1, 1,
        N'Stainless Steel Tumbler 500ml - Wholesale', N'Vacuum insulated stainless steel tumbler wholesale factory price.',
        N'tumbler, insulated bottle, drinkware, wholesale', GETDATE()),

    (6, N'Minimalist Smart Watch S2', N'minimalist-smart-watch-s2', N'SW-S2',
        N'1.85" AMOLED fitness smartwatch with heart rate, SpO2 and 100+ sport modes.',
        N'<p>Slim metal-body smartwatch with vivid AMOLED display. Tracks heart rate, blood oxygen, sleep and 100+ sports modes. IP68 water resistant with up to 10 days battery life.</p><ul><li>1.85 inch AMOLED always-on display</li><li>Heart rate & SpO2 monitoring</li><li>100+ workout modes</li><li>IP68 waterproof, 10-day battery</li></ul>',
        39.90, 32.90, 210, 5, 860, 3980, N'New,Hot', 0.18,
        N'/Content/images/products/watch-main.jpg', NULL, NULL, 1, 1,
        N'Minimalist Smart Watch S2 Wholesale', N'AMOLED fitness smartwatch factory wholesale.',
        N'smart watch, amoled, fitness tracker, wholesale', GETDATE()),

    (1, N'Portable Bluetooth Speaker 20W', N'portable-bluetooth-speaker-20w', N'BSP-20',
        N'Rich bass 20W wireless speaker, IPX7 waterproof, 12h playtime, TWS pairing.',
        N'<p>Take your music anywhere. Dual drivers deliver 20W punchy sound with enhanced bass. IPX7 waterproof housing, built-in power bank and true wireless stereo pairing for two speakers.</p><ul><li>20W dual-driver output</li><li>IPX7 waterproof</li><li>12 hours playtime at 50% volume</li><li>TWS stereo pairing & built-in mic</li></ul>',
        24.50, 19.90, 400, 10, 720, 3110, N'Sale', 0.55,
        N'/Content/images/products/speaker-main.jpg', NULL, NULL, 1, 1,
        N'Portable Bluetooth Speaker 20W Wholesale', N'Waterproof 20W bluetooth speaker factory price.',
        N'bluetooth speaker, waterproof speaker, wholesale', GETDATE()),

    (3, N'GaN Fast Charger 65W USB-C', N'gan-fast-charger-65w-usb-c', N'GAN-65',
        N'Compact 3-port GaN wall charger (2x USB-C + 1x USB-A), PD 3.0 / QC 4.0.',
        N'<p>Next-generation gallium nitride technology in a pocket-sized body. Delivers up to 65W to charge laptops, tablets and phones simultaneously with smart power distribution and multi-protection safety.</p><ul><li>65W max output, 3 ports</li><li>GaN III compact design</li><li>PD 3.0 / QC 4.0 / PPS</li><li>CE / FCC / RoHS certified</li></ul>',
        18.90, 15.50, 900, 20, 1520, 4600, N'Hot,Sale', 0.20,
        N'/Content/images/products/charger-main.jpg', NULL, NULL, 0, 1,
        N'GaN 65W USB-C Charger Wholesale', N'3-port GaN fast charger factory wholesale.',
        N'gan charger, usb c charger, pd charger, wholesale', GETDATE()),

    (4, N'Magnetic Wireless Power Bank 10000mAh', N'magnetic-wireless-power-bank-10000mah', N'PB-MAG10',
        N'MagSafe-compatible 15W magnetic wireless charging power bank with USB-C PD.',
        N'<p>Snap-on magnetic wireless charging meets 22.5W wired fast charge. 10000mAh capacity, slim profile, LED battery indicator and pass-through charging. Ideal for phones and earbuds on the go.</p><ul><li>10000mAh lithium polymer</li><li>15W magnetic wireless + 22.5W USB-C PD</li><li>Slim & lightweight</li><li>Multi-device charging</li></ul>',
        27.90, NULL, 340, 10, 640, 2870, N'New', 0.24,
        N'/Content/images/products/powerbank-main.jpg', NULL, NULL, 0, 1,
        N'Magnetic Wireless Power Bank 10000mAh', N'MagSafe compatible power bank wholesale.',
        N'power bank, magnetic charger, wireless, wholesale', GETDATE()),

    (5, N'Ceramic Coffee Mug Set of 4', N'ceramic-coffee-mug-set-of-4', N'CM-SET4',
        N'Matte glaze stoneware mugs, 350ml each, dishwasher & microwave safe.',
        N'<p>Modern minimalist stoneware mugs with a comfortable ergonomic handle and matte finish. Set of 4 in neutral tones, perfect for coffee, tea and gifts. Custom packaging available.</p><ul><li>Set of 4 x 350ml</li><li>Matte glaze stoneware</li><li>Dishwasher & microwave safe</li><li>Gift box packaging</li></ul>',
        21.00, 17.50, 280, 8, 430, 1990, N'Sale', 1.40,
        N'/Content/images/products/mugset-main.jpg', NULL, NULL, 0, 1,
        N'Ceramic Coffee Mug Set of 4 Wholesale', N'Matte stoneware mug set factory wholesale.',
        N'ceramic mug, coffee cup, drinkware, wholesale', GETDATE()),

    (4, N'LED Desk Lamp with USB Port', N'led-desk-lamp-with-usb-port', N'LMP-USB',
        N'Dimmable eye-care LED lamp with 3 color modes, touch control and USB charging port.',
        N'<p>Flexible gooseneck LED desk lamp with flicker-free eye-care lighting. Three color temperatures and 5 dimming levels, plus a built-in 5V USB port to charge your devices while you work.</p><ul><li>3 color modes x 5 brightness levels</li><li>Flicker-free eye-care LED</li><li>Built-in USB charging port</li><li>Foldable & space-saving</li></ul>',
        16.80, NULL, 520, 12, 510, 2340, N'New', 0.65,
        N'/Content/images/products/lamp-main.jpg', NULL, NULL, 0, 1,
        N'LED Desk Lamp with USB Port Wholesale', N'Eye-care dimmable LED desk lamp factory price.',
        N'led lamp, desk lamp, usb lamp, wholesale', GETDATE());

    INSERT INTO dbo.ProductImages (ProductId, ImageUrl, AltText, SortOrder) VALUES
    (1, N'/Content/images/products/earbuds-main.jpg', N'Earbuds front view', 1),
    (1, N'/Content/images/products/earbuds-side.jpg', N'Earbuds side profile', 2),
    (1, N'/Content/images/products/earbuds-case.jpg', N'Charging case open', 3),
    (2, N'/Content/images/products/tumbler-main.jpg', N'Tumbler front view', 1),
    (2, N'/Content/images/products/tumbler-lid.jpg', N'Tumbler lid detail', 2),
    (3, N'/Content/images/products/watch-main.jpg', N'Smart watch front', 1),
    (3, N'/Content/images/products/watch-side.jpg', N'Smart watch side', 2),
    (4, N'/Content/images/products/speaker-main.jpg', N'Speaker front', 1),
    (5, N'/Content/images/products/charger-main.jpg', N'GaN charger', 1),
    (6, N'/Content/images/products/powerbank-main.jpg', N'Power bank', 1),
    (7, N'/Content/images/products/mugset-main.jpg', N'Mug set', 1),
    (8, N'/Content/images/products/lamp-main.jpg', N'LED desk lamp', 1);
END
GO

/*-------------------- 7. Demo specs --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.ProductSpecs)
BEGIN
    INSERT INTO dbo.ProductSpecs (ProductId, SpecName, SpecValue, SortOrder) VALUES
    (1, N'Bluetooth Version', N'5.3', 1), (1, N'Battery Life', N'24h with case', 2),
    (1, N'Noise Cancelling', N'ANC + ENC', 3), (1, N'Water Resistance', N'IPX5', 4), (1, N'Charging Port', N'USB-C', 5),
    (2, N'Capacity', N'500ml / 17oz', 1), (2, N'Material', N'18/8 Stainless Steel', 2),
    (2, N'Insulation', N'12h hot / 24h cold', 3), (2, N'Lid', N'BPA-free flip lid', 4), (2, N'Custom Logo', N'Available', 5),
    (3, N'Display', N'1.85" AMOLED', 1), (3, N'Battery', N'Up to 10 days', 2),
    (3, N'Waterproof', N'IP68', 3), (3, N'Sensors', N'Heart rate, SpO2, accelerometer', 4),
    (4, N'Output Power', N'20W', 1), (4, N'Waterproof', N'IPX7', 2), (4, N'Playtime', N'12 hours', 3), (4, N'Pairing', N'TWS supported', 4),
    (5, N'Max Output', N'65W', 1), (5, N'Ports', N'2x USB-C + 1x USB-A', 2), (5, N'Protocol', N'PD 3.0 / QC 4.0', 3), (5, N'Certification', N'CE/FCC/RoHS', 4),
    (6, N'Capacity', N'10000mAh', 1), (6, N'Wireless Output', N'15W magnetic', 2), (6, N'Wired Output', N'22.5W USB-C PD', 3),
    (7, N'Set Includes', N'4 mugs', 1), (7, N'Capacity per Mug', N'350ml', 2), (7, N'Material', N'Stoneware', 3), (7, N'Care', N'Dishwasher safe', 4),
    (8, N'Light Source', N'LED eye-care', 1), (8, N'Color Modes', N'3 (Warm/Neutral/Cool)', 2), (8, N'Brightness', N'5 levels', 3), (8, N'Extra', N'5V USB charging port', 4);
END
GO

/*-------------------- 8. Demo reviews --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.ProductReviews)
BEGIN
    INSERT INTO dbo.ProductReviews (ProductId, CustomerName, CustomerEmail, Rating, Title, Content, IsVerifiedPurchase, Status, CreatedOn) VALUES
    (1, N'Michael B.', N'michael@example.com', 5, N'Excellent sound for the price', N'The ANC works surprisingly well and the battery easily lasts a full work week. Great margin for our store, customers love them.', 1, 1, GETDATE()-12),
    (1, N'Sarah K.', N'sarah@example.com', 4, N'Good quality, fast shipping', N'Paired instantly with my phone. Case feels solid. Delivery to Germany took 9 days.', 1, 1, GETDATE()-8),
    (1, N'David L.', N'david@example.com', 5, N'Repeat order', N'Third time ordering these for resale. Consistent quality and responsive supplier.', 1, 1, GETDATE()-3),
    (2, N'Emma W.', N'emma@example.com', 5, N'Keeps coffee hot all morning', N'Heavy-duty steel, no leaks, and the lid design is clean. Our best-selling drinkware item.', 1, 1, GETDATE()-15),
    (2, N'Carlos M.', N'carlos@example.com', 4, N'Nice finish', N'Matte coating looks premium. Bulk packaging was neat and arrived undamaged.', 1, 1, GETDATE()-6),
    (3, N'Olivia R.', N'olivia@example.com', 5, N'AMOLED screen is stunning', N'Bright display even outdoors, accurate heart rate, and the battery lasts over a week.', 1, 1, GETDATE()-10),
    (4, N'James T.', N'james@example.com', 4, N'Punchy bass', N'Small but loud. Waterproof rating gave us confidence for summer stock.', 1, 1, GETDATE()-9),
    (5, N'Liam P.', N'liam@example.com', 5, N'Charges my laptop', N'Replaced a bulky brick charger. Handles my ultrabook and phone at the same time.', 1, 1, GETDATE()-5),
    (6, N'Nina S.', N'nina@example.com', 5, N'Super convenient magnetic charge', N'Snaps right on the back of the phone. Slim enough for a pocket.', 1, 1, GETDATE()-4),
    (7, N'Grace H.', N'grace@example.com', 4, N'Beautiful matte set', N'Packed securely in a gift box. Great for the homeware section.', 1, 1, GETDATE()-7);
END
GO

/*-------------------- 9. Demo coupons --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.Coupons)
BEGIN
    INSERT INTO dbo.Coupons (Code, Description, DiscountType, Value, MinOrderAmount, MaxUses, UsedCount, ValidFrom, ValidTo, IsActive) VALUES
    (N'WELCOME10', N'10% off your first order', 0, 0.10, 0, 0, 0, GETDATE()-30, DATEADD(YEAR,1,GETDATE()), 1),
    (N'BULK20', N'20% off orders over $300', 0, 0.20, 300, 0, 0, GETDATE()-30, DATEADD(YEAR,1,GETDATE()), 1),
    (N'SAVE15', N'$15 off orders over $100', 1, 15.00, 100, 0, 0, GETDATE()-30, DATEADD(YEAR,1,GETDATE()), 1),
    (N'FREESHIP', N'Free standard shipping', 1, 8.00, 0, 0, 0, GETDATE()-30, DATEADD(YEAR,1,GETDATE()), 1);
END
GO

/*-------------------- 10. Demo banners --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.Banners)
BEGIN
    INSERT INTO dbo.Banners (Title, Subtitle, ButtonText, ButtonUrl, ImageUrl, SortOrder, IsActive) VALUES
    (N'Factory-Direct Wholesale from China', N'Consumer electronics, drinkware & lifestyle goods. Low MOQ, custom logo, worldwide shipping.', N'Shop All Products', N'/Product/List', N'/Content/images/banners/banner-1.jpg', 1, 1),
    (N'Up to 20% Off Summer Collection', N'Grab hot-selling TWS earbuds, smart watches and insulated tumblers at unbeatable prices.', N'Explore Deals', N'/Product/Deals', N'/Content/images/banners/banner-2.jpg', 2, 1),
    (N'Grow With Our Affiliate Program', N'Refer customers and earn 5% to 10% commission on every completed order, paid via PayPal or Western Union.', N'Explore Affiliate Program', N'/Distributor/Program', N'/Content/images/banners/banner-3.jpg', 3, 1);
END
GO

/*-------------------- 11. Demo shipping methods --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.ShippingMethods)
BEGIN
    INSERT INTO dbo.ShippingMethods (Name, Code, BaseFee, PerKgFee, FreeThreshold, EstimatedDays, SortOrder, IsActive) VALUES
    (N'Standard Air Mail', N'STANDARD', 6.00, 2.50, 150.00, N'10-18 business days', 1, 1),
    (N'Express Courier (DHL/FedEx)', N'EXPRESS', 18.00, 5.00, 400.00, N'3-6 business days', 2, 1),
    (N'Economy Sea Freight (Bulk)', N'SEA', 35.00, 1.20, NULL, N'25-40 business days', 3, 1);
END
GO

/*-------------------- 12. Extra settings --------------------*/
IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'SupportEmail')
    INSERT INTO dbo.Settings (SettingKey, SettingValue, Description, UpdatedOn) VALUES (N'SupportEmail', N'sales@trademall.example.com', N'Customer service email', GETDATE());
IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'WhatsApp')
    INSERT INTO dbo.Settings (SettingKey, SettingValue, Description, UpdatedOn) VALUES (N'WhatsApp', N'+8613800000000', N'WhatsApp support number', GETDATE());
IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = N'Skype')
    INSERT INTO dbo.Settings (SettingKey, SettingValue, Description, UpdatedOn) VALUES (N'Skype', N'trademall.support', N'Skype support ID', GETDATE());
GO

PRINT N'UpgradeIndependentSite completed successfully.';
GO
