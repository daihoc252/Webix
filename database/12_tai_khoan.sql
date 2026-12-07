-- ============================================
-- WEBIX — 12: Tài khoản an toàn hơn
--   Users.Password      : nới lên 200 ký tự để chứa chuỗi BĂM (Security/Passwords.cs). "" = chỉ đăng nhập Google.
--                         Mật khẩu cũ dạng chữ thường được web tự băm lại lúc khởi động.
--   Users.EmailConfirmed: 1 = đã bấm link xác nhận trong mail. Tài khoản cũ coi như đã xác nhận.
--   Users.GoogleId      : mã tài khoản Google đã liên kết (đăng nhập bằng Google)
-- Chạy được nhiều lần.
-- ============================================
USE WEBIXDB;
GO

ALTER TABLE Users ALTER COLUMN Password NVARCHAR(200) NOT NULL;
GO

IF COL_LENGTH('Users', 'EmailConfirmed') IS NULL
    ALTER TABLE Users ADD EmailConfirmed BIT NOT NULL CONSTRAINT DF_Users_EmailConfirmed DEFAULT 1;
GO

IF COL_LENGTH('Users', 'GoogleId') IS NULL
    ALTER TABLE Users ADD GoogleId NVARCHAR(100) NULL;
GO

-- Index thường (không UNIQUE có điều kiện): index có WHERE bắt mọi lệnh INSERT/UPDATE phải bật
-- QUOTED_IDENTIFIER, sqlcmd mặc định tắt → lỗi. Mỗi Google chỉ gắn 1 tài khoản đã do code đảm bảo
-- (AccountController.ExternalCallback tìm theo GoogleId trước).
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Users_GoogleId')
    DROP INDEX UX_Users_GoogleId ON Users;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Users_GoogleId')
    CREATE INDEX IX_Users_GoogleId ON Users (GoogleId);
GO
