/* ============================================
   WEBIX — 05_lien_he.sql
   Lưu tin nhắn khách gửi từ trang Liên hệ (/Home/Contact).
   Nhân viên xem và đánh dấu đã xử lý ở /Admin/Contacts.
   Chạy được nhiều lần.
============================================ */

USE WEBIXDB;
GO

IF OBJECT_ID('dbo.ContactMessages', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ContactMessages
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ContactMessages PRIMARY KEY,
        Name        NVARCHAR(100)  NOT NULL,
        Email       NVARCHAR(100)  NOT NULL,
        Phone       NVARCHAR(20)   NULL,
        Topic       NVARCHAR(30)   NOT NULL,          -- Consult / Support / Payment / Custom / Other
        Message     NVARCHAR(2000) NOT NULL,
        UserId      INT            NULL CONSTRAINT FK_ContactMessages_Users REFERENCES dbo.Users(Id), -- nếu khách đã đăng nhập
        CreatedAt   DATETIME2      NOT NULL CONSTRAINT DF_ContactMessages_CreatedAt DEFAULT SYSDATETIME(),
        IsHandled   BIT            NOT NULL CONSTRAINT DF_ContactMessages_IsHandled DEFAULT 0,
        HandledById INT            NULL CONSTRAINT FK_ContactMessages_HandledBy REFERENCES dbo.Users(Id)
    );
END
GO

SELECT name FROM sys.tables ORDER BY name;
GO
