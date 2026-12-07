/* ============================================
   WEBIX — 03_don_hang.sql
   Bảng đơn hàng cho website bán template (sản phẩm số, không giao hàng).

   Orders.Status:
     Pending   : Chờ thanh toán
     Paid      : Đã thanh toán (chờ gửi file)
     Completed : Hoàn tất (đã gửi link tải template)
     Cancelled : Đã hủy

   OrderDetails lưu lại tên + giá lúc mua, nên sản phẩm có bị sửa giá
   hoặc bị xóa thì đơn hàng cũ vẫn đúng (ProductId → NULL khi xóa sản phẩm).
   Chạy được nhiều lần.
============================================ */

USE WEBIXDB;
GO

IF OBJECT_ID('dbo.Orders', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders
    (
        Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
        Code          NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Orders_Code UNIQUE,   -- mã đơn, ví dụ WX0001
        UserId        INT           NOT NULL CONSTRAINT FK_Orders_Users REFERENCES dbo.Users(Id),
        CustomerName  NVARCHAR(100) NOT NULL,
        CustomerEmail NVARCHAR(100) NOT NULL,                                    -- email nhận link tải
        Phone         NVARCHAR(20)  NULL,
        Note          NVARCHAR(500) NULL,                                        -- ghi chú của khách
        PaymentMethod NVARCHAR(30)  NOT NULL CONSTRAINT DF_Orders_Payment DEFAULT N'BankTransfer',
        Total         DECIMAL(18,0) NOT NULL CONSTRAINT DF_Orders_Total DEFAULT 0,
        Status        NVARCHAR(20)  NOT NULL CONSTRAINT DF_Orders_Status DEFAULT N'Pending',
        CreatedAt     DATETIME2     NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT SYSDATETIME(),
        HandledById   INT           NULL CONSTRAINT FK_Orders_HandledBy REFERENCES dbo.Users(Id), -- nhân viên xử lý
        StaffNote     NVARCHAR(500) NULL                                         -- ghi chú nội bộ
    );
END
GO

IF OBJECT_ID('dbo.OrderDetails', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderDetails
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderDetails PRIMARY KEY,
        OrderId     INT           NOT NULL CONSTRAINT FK_OrderDetails_Orders
                        REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
        ProductId   INT           NULL CONSTRAINT FK_OrderDetails_Products
                        REFERENCES dbo.Products(Id) ON DELETE SET NULL,
        ProductName NVARCHAR(200) NOT NULL,
        Price       DECIMAL(18,0) NOT NULL,
        Quantity    INT           NOT NULL CONSTRAINT DF_OrderDetails_Quantity DEFAULT 1
    );
END
GO

SELECT name FROM sys.tables ORDER BY name;
GO
