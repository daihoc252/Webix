-- ============================================
-- WEBIX — 10: Tự xác nhận chuyển khoản
--   PaymentTransactions: mọi giao dịch tiền vào do ngân hàng báo về (qua SePay webhook).
--   ProviderTxnId duy nhất → ngân hàng gửi lại cùng giao dịch cũng không cộng 2 lần.
--   Result: Matched (khớp đơn, đã xác nhận) / Underpaid (chuyển thiếu) / NoOrder (không tìm thấy mã đơn)
--           / AlreadyPaid (đơn đã thanh toán trước đó)
-- Chạy được nhiều lần.
-- ============================================
USE WEBIXDB;
GO

IF OBJECT_ID('PaymentTransactions') IS NULL
BEGIN
    CREATE TABLE PaymentTransactions (
        Id            INT IDENTITY(1,1) PRIMARY KEY,
        Provider      NVARCHAR(20)  NOT NULL,              -- SePay / Test
        ProviderTxnId NVARCHAR(50)  NOT NULL,              -- mã giao dịch bên cổng thanh toán
        Gateway       NVARCHAR(50)  NULL,                  -- tên ngân hàng
        Amount        DECIMAL(18,0) NOT NULL,
        Content       NVARCHAR(500) NULL,                  -- nội dung chuyển khoản
        ReferenceCode NVARCHAR(100) NULL,                  -- mã tham chiếu của ngân hàng
        TransactionAt DATETIME2     NULL,                  -- giờ tiền vào (theo ngân hàng)
        OrderId       INT           NULL REFERENCES Orders(Id) ON DELETE SET NULL,
        Result        NVARCHAR(20)  NOT NULL,
        CreatedAt     DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
        CONSTRAINT UQ_PaymentTransactions_Provider UNIQUE (Provider, ProviderTxnId)
    );
    CREATE INDEX IX_PaymentTransactions_CreatedAt ON PaymentTransactions (CreatedAt DESC);
END
GO
