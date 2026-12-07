using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace WEBIX.Services.Mail
{
    /// <summary>
    /// Chạy nền: lấy mail trong EmailQueue ra gửi qua Gmail SMTP.
    /// Chưa cấu hình Gmail → lưu thành file .eml trong App_Data/mails (mở bằng Outlook/Thunderbird để xem).
    /// Gửi lỗi thì thử lại 3 lần rồi ghi log, không làm hỏng trang web.
    /// </summary>
    public class EmailSenderService : BackgroundService
    {
        private readonly EmailQueue _queue;
        private readonly MailSettings _settings;
        private readonly ILogger<EmailSenderService> _logger;
        private readonly string _pickupFolder;

        public EmailSenderService(EmailQueue queue, IOptions<MailSettings> settings, ILogger<EmailSenderService> logger, IWebHostEnvironment env)
        {
            _queue = queue;
            _settings = settings.Value;
            _logger = logger;
            _pickupFolder = Path.Combine(env.ContentRootPath, "App_Data", "mails");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_settings.IsConfigured)
                _logger.LogWarning("Chưa cấu hình Gmail (Mail__Username / Mail__Password trong .env). Mail sẽ được lưu vào {Folder}", _pickupFolder);

            await foreach (var message in _queue.ReadAllAsync(stoppingToken))
            {
                var mime = Build(message);
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    try
                    {
                        if (_settings.IsConfigured) await SendSmtpAsync(mime, stoppingToken);
                        else await SaveToFolderAsync(mime, stoppingToken);

                        _logger.LogInformation("Đã gửi mail \"{Subject}\" tới {To}", message.Subject, message.To);
                        break;
                    }
                    catch (Exception ex) when (attempt < 3 && !stoppingToken.IsCancellationRequested)
                    {
                        _logger.LogWarning(ex, "Gửi mail lỗi (lần {Attempt}), thử lại...", attempt);
                        await Task.Delay(TimeSpan.FromSeconds(5 * attempt), stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Không gửi được mail \"{Subject}\" tới {To}", message.Subject, message.To);
                    }
                }
            }
        }

        private MimeMessage Build(EmailMessage m)
        {
            var mime = new MimeMessage();
            var from = _settings.IsConfigured ? _settings.Username : "no-reply@webix.local";
            mime.From.Add(new MailboxAddress(_settings.FromName, from));
            mime.To.Add(new MailboxAddress(m.ToName ?? "", m.To));
            if (!string.IsNullOrEmpty(m.ReplyTo))
                mime.ReplyTo.Add(new MailboxAddress(_settings.FromName, m.ReplyTo));
            mime.Subject = m.Subject;

            // Cùng ThreadId → Gmail của khách gom thành 1 cuộc hội thoại
            if (!string.IsNullOrEmpty(m.ThreadId))
            {
                var root = $"{m.ThreadId}@webix";
                mime.InReplyTo = root;
                mime.References.Add(root);
            }

            mime.Body = new BodyBuilder { HtmlBody = m.Html, TextBody = HtmlToText(m.Html) }.ToMessageBody();
            return mime;
        }

        private async Task SendSmtpAsync(MimeMessage mime, CancellationToken ct)
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, SecureSocketOptions.StartTlsWhenAvailable, ct);
            await client.AuthenticateAsync(_settings.Username, _settings.Password, ct);
            await client.SendAsync(new MailKit.SendRequest(mime), ct);   // MailKit 5: gửi qua SendRequest
            await client.DisconnectAsync(true, ct);
        }

        private async Task SaveToFolderAsync(MimeMessage mime, CancellationToken ct)
        {
            Directory.CreateDirectory(_pickupFolder);
            var file = Path.Combine(_pickupFolder, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..8]}.eml");
            await mime.WriteToAsync(file, ct);
        }

        // Bản chữ thường cho trình đọc mail không hiện HTML
        private static string HtmlToText(string html)
        {
            var text = System.Text.RegularExpressions.Regex.Replace(html, @"<(br|/p|/tr|/h\d|/li)[^>]*>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            text = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", "");
            text = System.Net.WebUtility.HtmlDecode(text);
            return System.Text.RegularExpressions.Regex.Replace(text, @"\n\s*\n\s*\n+", "\n\n").Trim();
        }
    }
}
