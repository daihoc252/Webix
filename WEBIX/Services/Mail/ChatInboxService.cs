using System.Text.RegularExpressions;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MimeKit;
using WEBIX.Hubs;
using WEBIX.Models;

namespace WEBIX.Services.Mail
{
    /// <summary>
    /// Chạy nền: khách trả lời mail lịch sử chat → tin nhắn được đưa vào lại cuộc chat
    /// (nhân viên thấy ngay trên trang Chat, hội thoại tự mở lại).
    ///
    ///   - Đã cấu hình Gmail: cứ PollSeconds giây đọc hộp thư qua IMAP, lấy mail CHƯA ĐỌC gửi tới
    ///     địa chỉ "+chat-..." (xem Services/ChatMailer.cs), xử lý xong đánh dấu đã đọc.
    ///   - Chưa cấu hình (chạy thử ở máy): đọc file .eml bỏ vào App_Data/mail-inbox,
    ///     xử lý xong chuyển sang App_Data/mail-inbox/done.
    ///
    /// Chống giả mạo: địa chỉ có chữ ký HMAC + người gửi phải đúng email của khách trong cuộc chat.
    /// </summary>
    public class ChatInboxService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly IHubContext<ChatHub> _hub;
        private readonly ChatPresence _presence;
        private readonly MailSettings _settings;
        private readonly ILogger<ChatInboxService> _logger;
        private readonly string _devInbox;
        private readonly bool _isDev;

        public ChatInboxService(IServiceScopeFactory scopes, IHubContext<ChatHub> hub, ChatPresence presence,
                                IOptions<MailSettings> settings, ILogger<ChatInboxService> logger, IWebHostEnvironment env)
        {
            _scopes = scopes;
            _hub = hub;
            _presence = presence;
            _settings = settings.Value;
            _logger = logger;
            _devInbox = Path.Combine(env.ContentRootPath, "App_Data", "mail-inbox");
            _isDev = env.IsDevelopment();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_settings.IsConfigured && !_isDev) return;   // không có Gmail thì không có gì để đọc

            var delay = TimeSpan.FromSeconds(_settings.IsConfigured ? Math.Max(10, _settings.PollSeconds) : 3);
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);   // đợi web khởi động xong

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (_settings.IsConfigured) await PollImapAsync(stoppingToken);
                    else await PollFolderAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Đọc mail trả lời chat lỗi, sẽ thử lại");
                }
                await Task.Delay(delay, stoppingToken);
            }
        }

        // ---------- Gmail (IMAP) ----------
        private async Task PollImapAsync(CancellationToken ct)
        {
            using var client = new ImapClient();
            await client.ConnectAsync(_settings.ImapHost, _settings.ImapPort, MailKit.Security.SecureSocketOptions.SslOnConnect, ct);
            await client.AuthenticateAsync(_settings.Username, _settings.Password, ct);

            var inbox = client.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadWrite, ct);
            var ids = await inbox.SearchAsync(SearchQuery.NotSeen.And(SearchQuery.ToContains("+chat-")), ct);

            foreach (var uid in ids)
            {
                var message = await inbox.GetMessageAsync(uid, ct);
                await HandleAsync(message, ct);
                await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true, ct);
            }
            await client.DisconnectAsync(true, ct);
        }

        // ---------- Chạy thử: thư mục App_Data/mail-inbox ----------
        private async Task PollFolderAsync(CancellationToken ct)
        {
            if (!Directory.Exists(_devInbox)) return;
            var done = Path.Combine(_devInbox, "done");

            foreach (var file in Directory.GetFiles(_devInbox, "*.eml"))
            {
                MimeMessage message;
                try { message = await MimeMessage.LoadAsync(file, ct); }
                catch (IOException) { continue; }   // file đang được ghi dở, lần sau đọc

                await HandleAsync(message, ct);
                Directory.CreateDirectory(done);
                File.Move(file, Path.Combine(done, Path.GetFileName(file)), true);
            }
        }

        // ---------- Đưa mail vào cuộc chat ----------
        private async Task HandleAsync(MimeMessage message, CancellationToken ct)
        {
            // Tìm cuộc chat từ địa chỉ người nhận (To / Cc / Delivered-To)
            var recipients = message.To.Mailboxes.Concat(message.Cc.Mailboxes).Select(m => m.Address)
                .Concat(message.Headers.Where(h => h.Field.Equals("Delivered-To", StringComparison.OrdinalIgnoreCase)).Select(h => h.Value.Trim()));
            int? convId = recipients.Select(a => ChatMailer.ParseReplyAddress(_settings, a)).FirstOrDefault(id => id != null);
            if (convId == null)
            {
                _logger.LogWarning("Bỏ qua mail \"{Subject}\": địa chỉ trả lời không hợp lệ", message.Subject);
                return;
            }

            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<WebixdbContext>();
            var conv = await db.ChatConversations.FindAsync(new object[] { convId.Value }, ct);
            var sender = message.From.Mailboxes.FirstOrDefault()?.Address;

            if (conv == null || string.IsNullOrEmpty(conv.VisitorEmail) ||
                !string.Equals(sender, conv.VisitorEmail, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Bỏ qua mail trả lời chat #{Id}: người gửi không phải khách của cuộc chat", convId);
                return;
            }

            var text = ExtractReply(message);
            if (text.Length == 0) return;
            if (text.Length > 1000) text = text[..1000];

            var msg = new ChatMessage
            {
                ConversationId = conv.Id,
                FromStaff = false,
                Content = text,
                CreatedAt = DateTime.Now
            };
            bool wasClosed = conv.Status == "Closed";
            conv.Status = "Open";                         // khách nhắn lại → mở lại hội thoại
            conv.LastMessageAt = msg.CreatedAt;
            db.ChatMessages.Add(msg);
            await db.SaveChangesAsync(ct);
            _presence.ResetReplyMail(conv.Id);

            var dto = ChatMessageDto.From(msg, null);
            await _hub.Clients.Group(ChatHub.ConversationGroup(conv.Id)).SendAsync("ReceiveMessage", dto, ct);
            await _hub.Clients.Group(ChatHub.StaffGroup).SendAsync("ReceiveMessage", dto, ct);
            if (wasClosed)
                await _hub.Clients.Group(ChatHub.ConversationGroup(conv.Id)).SendAsync("ConversationClosed", false, ct);

            var summary = await db.ChatConversations.Where(c => c.Id == conv.Id).Select(ChatConversationSummary.Select).FirstOrDefaultAsync(ct);
            if (summary != null)
                await _hub.Clients.Group(ChatHub.StaffGroup).SendAsync("ConversationUpdated", summary, ct);

            _logger.LogInformation("Khách trả lời mail → thêm tin vào cuộc chat #{Id}", conv.Id);
        }

        /// <summary>
        /// Chỉ lấy phần khách mới viết, bỏ phần trích dẫn mail cũ mà app mail tự chèn bên dưới
        /// ("Vào ... đã viết:", "On ... wrote:", các dòng bắt đầu bằng ">").
        /// </summary>
        public static string ExtractReply(MimeMessage message)
        {
            var body = message.TextBody;
            if (string.IsNullOrWhiteSpace(body) && message.HtmlBody != null)
            {
                var html = Regex.Replace(message.HtmlBody, @"<blockquote[\s\S]*$", "", RegexOptions.IgnoreCase);   // Gmail đặt phần trích dẫn trong blockquote
                html = Regex.Replace(html, @"<(br|/p|/div)[^>]*>", "\n", RegexOptions.IgnoreCase);
                body = System.Net.WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", ""));
            }
            if (string.IsNullOrWhiteSpace(body)) return "";

            var lines = new List<string>();
            foreach (var raw in body.Replace("\r\n", "\n").Split('\n'))
            {
                var line = raw.TrimEnd();
                if (QuoteHeader.IsMatch(line)) break;
                if (line.StartsWith(">")) continue;
                lines.Add(line);
            }
            var text = string.Join("\n", lines).Trim();
            return Regex.Replace(text, @"\n{3,}", "\n\n");
        }

        // Dòng mở đầu phần trích dẫn của Gmail/Outlook (tiếng Việt + tiếng Anh)
        private static readonly Regex QuoteHeader = new(
            @"^(On .+wrote:|Vào .+đã viết:|Vào lúc .+|-----\s*Original Message\s*-----|-----\s*Thư gốc\s*-----|From: .+|Từ: .+)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
    }
}
