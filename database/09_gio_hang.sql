-- ============================================
-- WEBIX — 09: Giỏ hàng + thanh toán
--   OrderDetails.License : loại giấy phép lúc mua (personal = cá nhân, commercial = thương mại)
--   Products.DownloadUrl : link tải template (Google Drive, GitHub...), khách chỉ thấy khi đơn "Hoàn tất"
-- Chạy được nhiều lần.
-- ============================================
USE WEBIXDB;
GO

IF COL_LENGTH('OrderDetails', 'License') IS NULL
    ALTER TABLE OrderDetails ADD License NVARCHAR(20) NOT NULL
        CONSTRAINT DF_OrderDetails_License DEFAULT N'personal';
GO

IF COL_LENGTH('Products', 'DownloadUrl') IS NULL
    ALTER TABLE Products ADD DownloadUrl NVARCHAR(500) NULL;
GO
