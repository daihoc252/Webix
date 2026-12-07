-- ============================================
-- WEBIX — 13: Danh sách yêu thích
--   Wishlists: mỗi dòng = 1 template khách đã bấm ♥. Khóa chính (UserId, ProductId) nên không trùng.
--   Khách chưa đăng nhập: lưu tạm trong cookie "wx-wish", đăng nhập xong được gộp vào bảng này.
--   Xóa tài khoản hoặc xóa template → dòng yêu thích tự xóa theo (ON DELETE CASCADE).
-- Chạy được nhiều lần.
-- ============================================
USE WEBIXDB;
GO

IF OBJECT_ID('Wishlists', 'U') IS NULL
BEGIN
    CREATE TABLE Wishlists (
        UserId    INT       NOT NULL,
        ProductId INT       NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Wishlists_CreatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT PK_Wishlists PRIMARY KEY (UserId, ProductId),
        CONSTRAINT FK_Wishlists_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
        CONSTRAINT FK_Wishlists_Products FOREIGN KEY (ProductId) REFERENCES Products(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_Wishlists_ProductId ON Wishlists(ProductId);
END
GO
