using System.Threading.Channels;

namespace WEBIX.Services.Mail
{
    /// <summary>Một mail cần gửi.</summary>
    public class EmailMessage
    {
        public string To { get; set; } = "";
        public string? ToName { get; set; }
        public string Subject { get; set; } = "";
        public string Html { get; set; } = "";
        public string? ReplyTo { get; set; }          // địa chỉ khách bấm "Trả lời" sẽ gửi tới
        public string? ThreadId { get; set; }         // gom các mail cùng 1 cuộc chat / đơn hàng thành 1 luồng
    }

    /// <summary>
    /// Hàng đợi mail: controller chỉ "bỏ thư vào hòm" rồi trả trang ngay,
    /// EmailSenderService chạy nền lấy ra gửi (gửi SMTP mất vài giây, không để khách phải chờ).
    /// </summary>
    public class EmailQueue
    {
        private readonly Channel<EmailMessage> _channel = Channel.CreateUnbounded<EmailMessage>();

        public void Enqueue(EmailMessage message)
        {
            if (!string.IsNullOrWhiteSpace(message.To))
                _channel.Writer.TryWrite(message);
        }

        public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
    }
}
