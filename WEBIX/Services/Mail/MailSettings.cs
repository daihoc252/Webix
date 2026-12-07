namespace WEBIX.Services.Mail
{
    /// <summary>
    /// Cấu hình gửi/nhận mail (file .env → Mail__...). Xem hướng dẫn trong .env.example.
    /// Chưa điền Username/Password → không gửi thật, mail được lưu thành file .eml trong App_Data/mails để xem thử.
    /// </summary>
    public class MailSettings
    {
        // Gửi mail (SMTP). Gmail: smtp.gmail.com, cổng 587
        public string SmtpHost { get; set; } = "smtp.gmail.com";
        public int SmtpPort { get; set; } = 587;

        // Tài khoản Gmail + "Mật khẩu ứng dụng" 16 ký tự (KHÔNG phải mật khẩu đăng nhập Gmail)
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string FromName { get; set; } = "WEBIX";

        // Đọc mail khách trả lời (IMAP). Gmail: imap.gmail.com, cổng 993
        public string ImapHost { get; set; } = "imap.gmail.com";
        public int ImapPort { get; set; } = 993;
        public int PollSeconds { get; set; } = 30;

        // Khóa bí mật để ký địa chỉ trả lời (chống giả mạo). Để trống thì tự tạo từ Username + Password.
        public string ReplySecret { get; set; } = "";

        public bool IsConfigured => !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);
    }

    /// <summary>Địa chỉ gốc của website, dùng để tạo link trong mail (App__BaseUrl trong .env).</summary>
    public class AppSettings
    {
        public string BaseUrl { get; set; } = "";
    }
}
