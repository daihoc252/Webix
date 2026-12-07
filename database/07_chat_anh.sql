-- ============================================
-- WEBIX — 07: Cho phép gửi ảnh trong chat
-- Thêm cột ImageUrl vào ChatMessages (đường dẫn ảnh trong wwwroot/uploads/chat)
-- ============================================
USE WEBIXDB;
GO

IF COL_LENGTH('ChatMessages', 'ImageUrl') IS NULL
    ALTER TABLE ChatMessages ADD ImageUrl NVARCHAR(300) NULL;
GO
