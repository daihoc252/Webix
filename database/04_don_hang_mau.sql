/* ============================================
   WEBIX — 04_don_hang_mau.sql
   DỮ LIỆU MẪU: vài đơn hàng để thử trang quản trị khi chưa làm trang Thanh toán.
   Mã đơn bắt đầu bằng "DEMO" để dễ nhận biết.
   Chỉ thêm khi chưa có đơn mẫu nào.

   Xóa dữ liệu mẫu (OrderDetails tự xóa theo):
     DELETE FROM Orders WHERE Code LIKE N'DEMO%';
============================================ */

USE WEBIXDB;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Orders WHERE Code LIKE N'DEMO%')
BEGIN
    DECLARE @u2 INT = (SELECT Id FROM dbo.Users WHERE Email = N'user@gmail.com');
    DECLARE @u3 INT = (SELECT TOP 1 Id FROM dbo.Users WHERE Role = N'Customer' AND Id <> @u2 ORDER BY Id);
    IF @u3 IS NULL SET @u3 = @u2;

    DECLARE @orders TABLE (Code NVARCHAR(20), UserId INT, Status NVARCHAR(20), Payment NVARCHAR(30), DaysAgo INT, Note NVARCHAR(500));
    INSERT INTO @orders VALUES
        (N'DEMO0001', @u2, N'Completed', N'BankTransfer', 26, NULL),
        (N'DEMO0002', @u3, N'Completed', N'Momo',         21, N'Cần hóa đơn VAT'),
        (N'DEMO0003', @u2, N'Completed', N'BankTransfer', 15, NULL),
        (N'DEMO0004', @u3, N'Cancelled', N'Momo',         12, N'Đặt nhầm template'),
        (N'DEMO0005', @u2, N'Paid',      N'BankTransfer',  4, NULL),
        (N'DEMO0006', @u3, N'Paid',      N'Momo',          2, N'Gửi file qua email công ty giúp mình'),
        (N'DEMO0007', @u2, N'Pending',   N'BankTransfer',  1, NULL),
        (N'DEMO0008', @u3, N'Pending',   N'Momo',          0, NULL);

    INSERT INTO dbo.Orders (Code, UserId, CustomerName, CustomerEmail, Phone, Note, PaymentMethod, Status, CreatedAt)
    SELECT o.Code, o.UserId, ISNULL(u.Fullname, u.Email), u.Email, N'0900000000', o.Note, o.Payment, o.Status,
           DATEADD(HOUR, -(o.DaysAgo * 24 + 3), SYSDATETIME())
    FROM @orders o JOIN dbo.Users u ON u.Id = o.UserId;

    /* Chi tiết: mỗi đơn 1–2 template */
    DECLARE @items TABLE (Code NVARCHAR(20), ProductName NVARCHAR(200));
    INSERT INTO @items VALUES
        (N'DEMO0001', N'Startup Landing'), (N'DEMO0001', N'Dev Resume'),
        (N'DEMO0002', N'Admin Pro'),
        (N'DEMO0003', N'Shopify Lite'),
        (N'DEMO0004', N'Fashion Store'),
        (N'DEMO0005', N'Creative Folio'), (N'DEMO0005', N'Minimal Blog'),
        (N'DEMO0006', N'Admin Pro'),
        (N'DEMO0007', N'App Promo'),
        (N'DEMO0008', N'Startup Landing');

    INSERT INTO dbo.OrderDetails (OrderId, ProductId, ProductName, Price, Quantity)
    SELECT o.Id, p.Id, p.Name, p.Price, 1
    FROM @items i
    JOIN dbo.Orders o ON o.Code = i.Code
    JOIN dbo.Products p ON p.Name = i.ProductName;

    /* Tổng tiền = tổng chi tiết */
    UPDATE o SET Total = d.Sum
    FROM dbo.Orders o
    JOIN (SELECT OrderId, SUM(Price * Quantity) AS Sum FROM dbo.OrderDetails GROUP BY OrderId) d ON d.OrderId = o.Id
    WHERE o.Code LIKE N'DEMO%';
END
GO

SELECT Code, CustomerName, Status, Total, CreatedAt FROM dbo.Orders ORDER BY CreatedAt;
GO
