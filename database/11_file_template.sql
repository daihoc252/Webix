-- ============================================
-- WEBIX — 11: File template tải lên trực tiếp
--   Products.DownloadFile : tên file đã lưu trong WEBIX/App_Data/templates (không nằm trong wwwroot
--                           nên không ai mở thẳng được). Khách tải qua link có chữ ký: /Download/{mã đơn}/{mã sp}?t=...
--   Có file (hoặc DownloadUrl) → tiền vào là đơn tự "Hoàn tất" + mail link tải cho khách.
-- Chạy được nhiều lần.
-- ============================================
USE WEBIXDB;
GO

IF COL_LENGTH('Products', 'DownloadFile') IS NULL
    ALTER TABLE Products ADD DownloadFile NVARCHAR(200) NULL;
GO
