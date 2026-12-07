-- ============================================
-- WEBIX — 08: Ảnh đại diện cho tài khoản
-- Users.Avatar = đường dẫn ảnh trong wwwroot/uploads/avatars (NULL = dùng chữ cái đầu tên)
-- ============================================
USE WEBIXDB;
GO

IF COL_LENGTH('Users', 'Avatar') IS NULL
    ALTER TABLE Users ADD Avatar NVARCHAR(300) NULL;
GO
