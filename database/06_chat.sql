/* ============================================
   WEBIX — 06_chat.sql
   Chat trực tuyến (SignalR) giữa khách và nhân viên tư vấn.

   ChatConversations: mỗi khách 1 cuộc hội thoại
     - Khách đã đăng nhập: nhận ra bằng UserId
     - Khách vãng lai    : nhận ra bằng GuestKey (mã ngẫu nhiên lưu ở trình duyệt)
     - Status: Open (đang mở) / Closed (đã đóng, khách nhắn lại thì tự mở)
   ChatMessages: từng tin nhắn, FromStaff = 1 nếu nhân viên gửi
   Chạy được nhiều lần.
============================================ */

USE WEBIXDB;
GO

IF OBJECT_ID('dbo.ChatConversations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatConversations
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ChatConversations PRIMARY KEY,
        UserId          INT           NULL CONSTRAINT FK_ChatConversations_Users REFERENCES dbo.Users(Id),
        GuestKey        NVARCHAR(36)  NULL,
        VisitorName     NVARCHAR(100) NOT NULL,
        VisitorEmail    NVARCHAR(100) NULL,
        Status          NVARCHAR(10)  NOT NULL CONSTRAINT DF_ChatConversations_Status DEFAULT N'Open',
        AssignedStaffId INT           NULL CONSTRAINT FK_ChatConversations_Staff REFERENCES dbo.Users(Id),
        CreatedAt       DATETIME2     NOT NULL CONSTRAINT DF_ChatConversations_CreatedAt DEFAULT SYSDATETIME(),
        LastMessageAt   DATETIME2     NOT NULL CONSTRAINT DF_ChatConversations_LastMessageAt DEFAULT SYSDATETIME()
    );

    CREATE INDEX IX_ChatConversations_UserId ON dbo.ChatConversations(UserId);
    CREATE INDEX IX_ChatConversations_GuestKey ON dbo.ChatConversations(GuestKey);
END
GO

IF OBJECT_ID('dbo.ChatMessages', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatMessages
    (
        Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ChatMessages PRIMARY KEY,
        ConversationId INT            NOT NULL CONSTRAINT FK_ChatMessages_Conversations
                           REFERENCES dbo.ChatConversations(Id) ON DELETE CASCADE,
        FromStaff      BIT            NOT NULL,
        StaffId        INT            NULL CONSTRAINT FK_ChatMessages_Staff REFERENCES dbo.Users(Id),
        Content        NVARCHAR(1000) NOT NULL,
        CreatedAt      DATETIME2      NOT NULL CONSTRAINT DF_ChatMessages_CreatedAt DEFAULT SYSDATETIME(),
        IsRead         BIT            NOT NULL CONSTRAINT DF_ChatMessages_IsRead DEFAULT 0  -- bên kia đã đọc chưa
    );

    CREATE INDEX IX_ChatMessages_ConversationId ON dbo.ChatMessages(ConversationId);
END
GO

SELECT name FROM sys.tables ORDER BY name;
GO
