-- Danh mục và tồn kho mẫu cho bước chọn bắp nước POS.
USE [CinemaManagement];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @LockResult int;
    EXEC @LockResult = sys.sp_getapplock @Resource = N'CinemaManagement.DemoPos.Concessions',
        @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
    IF @LockResult < 0 THROW 51024, N'Không thể khóa dữ liệu bắp nước mẫu.', 1;

    DECLARE @UserId int = (SELECT TOP (1) UserAccountId FROM dbo.UserAccounts
        WHERE RoleCode IN ('Admin','Manager') AND IsActive = 1 ORDER BY UserAccountId);
    IF @UserId IS NULL THROW 51025, N'Cần tài khoản quản trị hoặc quản lý đang hoạt động.', 1;

    DECLARE @Demo TABLE (Code varchar(24) PRIMARY KEY, Name nvarchar(160), Category varchar(12),
        Description nvarchar(400), ImageName nvarchar(40), ListPrice decimal(19,0), SalePrice decimal(19,0), Stock int);
    INSERT @Demo VALUES
        ('DEMO-FNB-COMBO', N'Combo đôi', 'Combo', N'1 bắp lớn và 2 ly nước', N'combo.jpg', 139000, 125000, 60),
        ('DEMO-FNB-POPCORN-M', N'Bắp bơ vừa', 'Popcorn', N'Bắp rang vị bơ', N'popcorn.jpg', 55000, NULL, 80),
        ('DEMO-FNB-POPCORN-L', N'Bắp bơ lớn', 'Popcorn', N'Bắp rang vị bơ cỡ lớn', N'popcorn.jpg', 69000, NULL, 80),
        ('DEMO-FNB-COLA-M', N'Cola vừa', 'Drink', N'Nước ngọt có ga 500 ml', N'cola.jpg', 35000, NULL, 100),
        ('DEMO-FNB-COLA-L', N'Cola lớn', 'Drink', N'Nước ngọt có ga 700 ml', N'cola.jpg', 45000, NULL, 100),
        ('DEMO-FNB-FRIES', N'Khoai tây chiên', 'Snack', N'Khoai giòn ăn kèm tương cà', N'fries.jpg', 49000, NULL, 50);

    INSERT dbo.Products (ProductCode, ProductName, CategoryCode, Description, ImageUrl, ListPrice, SalePrice, IsAvailableOnline)
    SELECT demo.Code, demo.Name, demo.Category, demo.Description, CONCAT(N'/images/concessions/demo/', demo.ImageName),
        demo.ListPrice, demo.SalePrice, 0
    FROM @Demo AS demo
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Products AS existing WHERE existing.ProductCode = demo.Code);

    INSERT dbo.StockMovements (ProductId, MovementType, QuantityDelta, UnitCost, SupplierName, Note, CreatedByUserId)
    SELECT p.ProductId, 'Receipt', demo.Stock, 0, N'Storyline Demo', N'Tồn kho ban đầu F&B mẫu', @UserId
    FROM @Demo AS demo JOIN dbo.Products AS p ON p.ProductCode = demo.Code
    WHERE NOT EXISTS (SELECT 1 FROM dbo.StockMovements AS existing WHERE existing.ProductId = p.ProductId);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
