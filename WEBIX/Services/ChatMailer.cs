using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WEBIX.Hubs;
using WEBIX.Models;
using WEBIX.Services.Mail;

namespace WEBIX.Services
{
    /// <summary>
    /// Mail cho chat trực tuyến.
    ///
    /// Địa chỉ trả lời (Reply-To) riêng cho từng cuộc chat, dùng "dấu cộng" của Gmail:
    ///     webix.shop@gmail.com  →  webix.shop+chat-12-a1b2c3d4e5@gmail.com
    /// Mail gửi tới địa chỉ có dấu cộng vẫn vào hộp thư webix.shop@gmail.com, nhưng nhìn địa chỉ
    /// là biết thuộc cuộc chat số 12. Đuôi a1b2c3d4e5 là chữ ký HMAC: người ngoài không tự bịa
    /// được địa chỉ để chèn tin vào cuộc chat của người khác.
    /// </summary>
    public class ChatMailer
    {
        private static readonly Regex ReplyPattern = new(@"\+?chat-(\d+)-([0-9a-f]{10})@", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly TimeSpan ReplyMailGap = TimeSpan.FromMinutes(5);

        private readonly WebixdbContext _db;
        private readonly EmailQueue _queue;
        private readonly ChatPresence _presence;
        private readonly MailSettings _mail;
        private readonly OrderWorkflow _workflow;   // chỉ dùng BaseUrl()

        public ChatMailer(WebixdbContext db, EmailQueue queue, ChatPresence presence, IOptions<MailSettings> mail, OrderWorkflow workflow)
        {
            _db = db;
            _queue = queue;
            _presence = presence;
            _mail = mail.Value;
            _workflow = workflow;
        }

        /// <summary>Kết thúc phiên chat: gửi toàn bộ lịch sử vào mail khách.</summary>
        public async Task SendTranscriptAsync(ChatConversation conv)
        {
            if (string.IsNullOrWhiteSpace(conv.VisitorEmail)) return;

            var messages = await _db.ChatMessages.AsNoTracking()
                .Include(m => m.Staff)
                .Where(m => m.ConversationId == conv.Id)
                .OrderBy(m => m.Id)
                .ToListAsync();
            if (messages.Count == 0) return;

            _queue.Enqueue(EmailTemplates.ChatTranscript(conv, messages, ReplyAddress(_mail, conv.Id), _workflow.BaseUrl()));
        }

        /// <summary>Nhân viên trả lời mà khách không còn mở web → gửi tin đó qua mail (tối đa 1 mail / 5 phút).</summary>
        public void StaffReplyIfOffline(ChatConversation conv, string staffName, string content, string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(conv.VisitorEmail)) return;
            if (_presence.IsCustomerOnline(conv.Id)) return;
            if (!_presence.TryClaimReplyMail(conv.Id, ReplyMailGap)) return;

            _queue.Enqueue(EmailTemplates.ChatStaffReply(conv, staffName, content, imageUrl, ReplyAddress(_mail, conv.Id), _workflow.BaseUrl()));
        }

        // ---------- Địa chỉ trả lời có chữ ký ----------

        public static string ReplyAddress(MailSettings mail, int conversationId)
        {
            var tag = $"chat-{conversationId}-{Sign(mail, conversationId)}";
            if (!mail.IsConfigured) return $"{tag}@reply.webix.local";   // chạy thử chưa có Gmail

            var at = mail.Username.IndexOf('@');
            return at < 0 ? mail.Username : $"{mail.Username[..at]}+{tag}{mail.Username[at..]}";
        }

        /// <summary>Đọc mã cuộc chat từ địa chỉ người nhận. Chữ ký sai → null.</summary>
        public static int? ParseReplyAddress(MailSettings mail, string address)
        {
            var m = ReplyPattern.Match(address + "@");
            if (!m.Success || !int.TryParse(m.Groups[1].Value, out var id)) return null;

            var expected = Encoding.ASCII.GetBytes(Sign(mail, id));
            var given = Encoding.ASCII.GetBytes(m.Groups[2].Value.ToLowerInvariant());
            return CryptographicOperations.FixedTimeEquals(expected, given) ? id : null;
        }

        private static string Sign(MailSettings mail, int conversationId)
        {
            var secret = !string.IsNullOrWhiteSpace(mail.ReplySecret) ? mail.ReplySecret
                       : mail.IsConfigured ? mail.Username + "|" + mail.Password
                       : "webix-local-dev";
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes("chat:" + conversationId));
            return Convert.ToHexString(hash)[..10].ToLowerInvariant();
        }
    }
}
