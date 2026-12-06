/* ============================================
   WEBIX — 02_phan_quyen.sql
   Thêm phân quyền nhiều vai trò cho bảng Users.

   Role (vai trò):
     SuperAdmin : Admin gốc — toàn quyền, tạo/khóa tài khoản nhân viên
     Manager    : Quản lý — quản lý sản phẩm (thêm/sửa/xóa)
     Dev        : Lập trình viên — thêm/sửa template, không được xóa
     Sales      : Tư vấn bán hàng — chỉ xem sản phẩm, dashboard
     Customer   : Khách hàng — không vào được trang quản trị

   IsActive: 0 = tài khoản bị khóa, không đăng nhập được.
   Chạy được nhiều lần (có kiểm tra cột đã tồn tại).
============================================ */

USE WEBIXDB;
GO

IF COL_LENGTH('dbo.Users', 'Role') IS NULL
    ALTER TABLE dbo.Users
        ADD Role NVARCHAR(30) NOT NULL
            CONSTRAINT DF_Users_Role DEFAULT N'Customer';
GO

IF COL_LENGTH('dbo.Users', 'IsActive') IS NULL
    ALTER TABLE dbo.Users
        ADD IsActive BIT NOT NULL
            CONSTRAINT DF_Users_IsActive DEFAULT 1;
GO

/* Tài khoản admin cũ (IsAdmin = 1) trở thành Admin gốc */
UPDATE dbo.Users SET Role = N'SuperAdmin' WHERE IsAdmin = 1 AND Role = N'Customer';
GO

SELECT Id, Email, Role, IsAdmin, IsActive FROM dbo.Users;
GO
