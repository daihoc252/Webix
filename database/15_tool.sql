-- ============================================
-- WEBIX — 15: danh mục Tool + 2 extension Chrome
--   NTTU Schedule        : miễn phí (giá 0 → nút "Tải miễn phí", /Download/Free/{id})
--   Social Video Toolkit : 2.000đ
--   Demo      : WEBIX/wwwroot/demos/<tên>/index.html
--   Ảnh bìa   : WEBIX/wwwroot/images/templates/<tên>.jpg
--   File tải  : WEBIX/App_Data/templates/<tên>.zip    (tạo bằng: python tools/build_tools.py)
-- Khớp theo TÊN, đã có thì bỏ qua. Chạy được nhiều lần.
-- ============================================
USE WEBIXDB;
GO

SET XACT_ABORT ON;
BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = N'Tool')
    INSERT INTO Categories(Name) VALUES (N'Tool');
DECLARE @cat int = (SELECT Id FROM Categories WHERE Name = N'Tool');

IF NOT EXISTS (SELECT 1 FROM Products WHERE Name = N'NTTU Schedule')
    INSERT INTO Products(Name, Price, Image, Description, DemoUrl, Technology, DownloadUrl, DownloadFile, Sold, CategoryId)
    VALUES (N'NTTU Schedule', 0, N'/images/templates/nttu-schedule.jpg',
N'Extension Chrome xếp lịch học không trùng trên trang Đăng ký học phần NTTU, xuất ra Excel
- Tìm mọi tổ hợp lớp và nhóm thực hành không trùng giờ, xếp hạng theo ít ngày lên trường, ít tiết trống
- Lọc ngày nghỉ, khung tiết, khoảng tháng học, bỏ lớp đã đầy, tránh lớp đã đăng ký
- Chọn giảng viên yêu thích hoặc ghim cố định một lớp
- Nút “Mở trên trang” tự chọn đúng môn, lớp, nhóm thực hành
- Xuất Excel: danh sách lớp, thời khóa biểu tô màu, so sánh các phương án
- Chạy 100% trên trình duyệt, không gửi dữ liệu đi đâu, không tự bấm Đăng ký',
     N'/demos/nttu-schedule/index.html', N'Chrome Extension', NULL, N'nttu-schedule.zip', 0, @cat);

IF NOT EXISTS (SELECT 1 FROM Products WHERE Name = N'Social Video Toolkit')
    INSERT INTO Products(Name, Price, Image, Description, DemoUrl, Technology, DownloadUrl, DownloadFile, Sold, CategoryId)
    VALUES (N'Social Video Toolkit', 2000, N'/images/templates/social-video-toolkit.jpg',
N'Extension Chrome cho TikTok, YouTube, Facebook: tải video, tự lướt, chỉnh tốc độ
- Tải video TikTok không logo chỉ với một phím Shift+D
- Tự động lướt sang video kế trên TikTok, YouTube Shorts, Facebook Reels
- Chỉnh tốc độ phát trên cả 3 nền tảng, thanh âm lượng cho Facebook Stories/Reels
- Thanh công cụ dọc ngay trên video, đầy đủ phím tắt
- Ẩn thành phần giao diện rối mắt, thêm CSS tùy chỉnh
- Thu thập dữ liệu video, trang cá nhân, danh sách phát ra file CSV',
     N'/demos/social-video-toolkit/index.html', N'Chrome Extension', NULL, N'social-video-toolkit.zip', 0, @cat);

COMMIT;

SELECT c.Name AS Category, p.Id, p.Name, p.Price, p.DownloadFile
FROM Products p JOIN Categories c ON c.Id = p.CategoryId
WHERE c.Name = N'Tool'
ORDER BY p.Id;
GO
