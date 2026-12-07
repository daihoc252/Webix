-- ============================================
-- WEBIX — 14: 8 template mẫu có demo thật + file tải
--   Demo      : WEBIX/wwwroot/demos/<tên>/index.html  (ai cũng xem được)
--   Ảnh bìa   : WEBIX/wwwroot/images/templates/<tên>.jpg
--   File tải  : WEBIX/App_Data/templates/<tên>.zip    (tạo bằng: python tools/build_templates.py)
-- Khớp theo TÊN sản phẩm, chỉ sửa 8 template mẫu. Chạy được nhiều lần.
-- ============================================
USE WEBIXDB;
GO

DECLARE @map TABLE (Name NVARCHAR(200), Slug VARCHAR(50));
INSERT INTO @map VALUES
    (N'Startup Landing', 'startup-landing'),
    (N'App Promo',       'app-promo'),
    (N'Shopify Lite',    'shopify-lite'),
    (N'Fashion Store',   'fashion-store'),
    (N'Creative Folio',  'creative-folio'),
    (N'Dev Resume',      'dev-resume'),
    (N'Minimal Blog',    'minimal-blog'),
    (N'Admin Pro',       'admin-pro');

UPDATE p SET
    p.DemoUrl      = '/demos/' + m.Slug + '/index.html',
    p.Image        = '/images/templates/' + m.Slug + '.jpg',
    p.DownloadFile = m.Slug + '.zip'
FROM Products p
JOIN @map m ON m.Name = p.Name;

SELECT Id, Name, DemoUrl, Image, DownloadFile FROM Products ORDER BY Id;
GO
