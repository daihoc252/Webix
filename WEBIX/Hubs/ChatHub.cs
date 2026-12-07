using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.Services;

namespace WEBIX.Hubs
{
    /// <summary>
    /// Chat trực tuyến bằng SignalR. Địa chỉ kết nối: /hubs/chat (khai báo trong Program.cs)
    ///
    /// Nhóm (group) kết nối:
    ///   "chat-staff"      : mọi nhân viên tư vấn đang online → nhận MỌI tin nhắn
    ///   "chat-conv-{id}"  : các tab của khách trong cuộc hội thoại {id}
    ///
    /// Sự kiện server gửi về trình duyệt:
    ///   ReceiveMessage(ChatMessageDto)               : có tin nhắn mới
    ///   ConversationUpdated(ChatConversationSummary) : (nhân viên) danh sách hội thoại thay đổi
    ///   Typing(conversationId, fromStaff)            : bên kia đang gõ
    ///   ConversationClosed(bool)                     : (khách) hội thoại bị đóng / mở lại
    ///   StaffOnline(List<ChatStaffInfo>)             : (khách) danh sách nhân viên đang trực (rỗng = không ai)
    ///
    /// Mail (Services/ChatMailer.cs):
    ///   - Nhân viên đóng hội thoại → gửi toàn bộ lịch sử chat vào mail khách.
    ///   - Nhân viên trả lời lúc khách đã rời web → gửi tin đó qua mail.
    ///   - Khách trả lời mail → Services/Mail/ChatInboxService.cs đưa vào lại cuộc chat.
    /// </summary>
    public class ChatHub : Hub
    {
        public const string StaffGroup = "chat-staff";
        public static string ConversationGroup(int id) => $"chat-conv-{id}";

        private const int MaxLength = 1000;
        private const int HistorySize = 100;

        private readonly WebixdbContext _db;
        private readonly ChatPresence _presence;
        private readonly IWebHostEnvironment _env;
        private readonly ChatMailer _mailer;

        public ChatHub(WebixdbContext db, ChatPresence presence, IWebHostEnvironment env, ChatMailer mailer)
        {
            _db = db;
            _presence = presence;
            _env = env;
            _mailer = mailer;
        }

        // ---------- Ai đang kết nối ----------

        // Nhân viên được trả lời chat: Admin gốc, Quản lý, Tư vấn bán hàng
        private bool IsChatStaff => Context.User?.CanManageOrders() == true;

        private int? CurrentUserId =>
            int.TryParse(Context.User?.FindFirst("UserId")?.Value, out var id) ? id : null;

        // Khách vãng lai gửi mã ngẫu nhiên qua địa chỉ kết nối: /hubs/chat?guest=xxxx
        private string? GuestKey
        {
            get
            {
                var raw = Context.GetHttpContext()?.Request.Query["guest"].ToString();
                return Guid.TryParse(raw, out var g) ? g.ToString() : null;
            }
        }

        public override async Task OnConnectedAsync()
        {
            if (IsChatStaff && CurrentUserId is int staffId)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, StaffGroup);
                // Lấy ảnh đại diện từ DB (cookie có thể là ảnh cũ nếu vừa đổi ở máy khác)
                var avatar = await _db.Users.Where(u => u.Id == staffId).Select(u => u.Avatar).FirstOrDefaultAsync();
                if (_presence.Add(Context.ConnectionId, staffId, Context.User?.Identity?.Name ?? "Nhân viên", avatar))
                    await Clients.All.SendAsync("StaffOnline", _presence.Staff);
            }
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (_presence.Remove(Context.ConnectionId))
                await Clients.All.SendAsync("StaffOnline", _presence.Staff);
            await base.OnDisconnectedAsync(exception);
        }

        // ============================================
        // PHÍA KHÁCH (ô chat ở góc màn hình)
        // ============================================

        /// <summary>Ô chat vừa kết nối: lấy lại lịch sử nếu đã từng chat.</summary>
        public async Task<ChatCustomerSession> Resume()
        {
            var session = new ChatCustomerSession { Staff = _presence.Staff };
            var conv = await FindVisitorConversation();

            if (conv == null)
            {
                session.NeedsName = CurrentUserId == null;
                return session;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, ConversationGroup(conv.Id));
            _presence.WatchConversation(Context.ConnectionId, conv.Id);

            session.HasConversation = true;
            session.IsClosed = conv.Status == "Closed";
            session.Messages = await LoadMessages(conv.Id);
            session.Unread = await _db.ChatMessages.CountAsync(m => m.ConversationId == conv.Id && m.FromStaff && !m.IsRead);
            return session;
        }

        /// <summary>Khách gửi tin (chữ và/hoặc ảnh đã tải lên qua /Chat/Upload). Lần đầu sẽ tạo cuộc hội thoại.</summary>
        public async Task SendFromCustomer(string? content, string? guestName, string? guestEmail, string? imageUrl)
        {
            imageUrl = CheckImage(imageUrl);
            content = Clean(content, imageUrl != null);
            var conv = await FindVisitorConversation();

            if (conv == null)
            {
                conv = await CreateConversation(guestName, guestEmail);
                await Groups.AddToGroupAsync(Context.ConnectionId, ConversationGroup(conv.Id));
            }
            _presence.WatchConversation(Context.ConnectionId, conv.Id);
            _presence.ResetReplyMail(conv.Id);

            bool wasClosed = conv.Status == "Closed";
            var message = new ChatMessage
            {
                ConversationId = conv.Id,
                FromStaff = false,
                Content = content,
                ImageUrl = imageUrl,
                CreatedAt = DateTime.Now
            };
            conv.Status = "Open";
            conv.LastMessageAt = message.CreatedAt;
            _db.ChatMessages.Add(message);
            await _db.SaveChangesAsync();

            var dto = ChatMessageDto.From(message, null);
            await Clients.Group(ConversationGroup(conv.Id)).SendAsync("ReceiveMessage", dto);
            await Clients.Group(StaffGroup).SendAsync("ReceiveMessage", dto);
            if (wasClosed)
                await Clients.Group(ConversationGroup(conv.Id)).SendAsync("ConversationClosed", false);
            await BroadcastSummary(conv.Id);
        }

        /// <summary>Khách mở ô chat: đánh dấu đã đọc tin của nhân viên.</summary>
        public async Task MarkReadByCustomer()
        {
            var conv = await FindVisitorConversation();
            if (conv == null) return;

            await _db.ChatMessages
                .Where(m => m.ConversationId == conv.Id && m.FromStaff && !m.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));
        }

        /// <summary>Khách đang gõ → báo cho nhân viên.</summary>
        public async Task CustomerTyping()
        {
            var conv = await FindVisitorConversation();
            if (conv != null)
                await Clients.Group(StaffGroup).SendAsync("Typing", conv.Id, false);
        }

        // ============================================
        // PHÍA NHÂN VIÊN (/Admin/Chat)
        // ============================================

        /// <summary>Mở một hội thoại: trả về lịch sử và đánh dấu đã đọc.</summary>
        [Authorize(Policy = AppPolicies.ManageOrders)]
        public async Task<List<ChatMessageDto>> OpenConversation(int conversationId)
        {
            await MarkRead(conversationId);
            return await LoadMessages(conversationId);
        }

        [Authorize(Policy = AppPolicies.ManageOrders)]
        public async Task MarkRead(int conversationId)
        {
            int changed = await _db.ChatMessages
                .Where(m => m.ConversationId == conversationId && !m.FromStaff && !m.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));

            if (changed > 0) await BroadcastSummary(conversationId);
        }

        [Authorize(Policy = AppPolicies.ManageOrders)]
        public async Task SendFromStaff(int conversationId, string? content, string? imageUrl)
        {
            imageUrl = CheckImage(imageUrl);
            content = Clean(content, imageUrl != null);
            var conv = await _db.ChatConversations.FindAsync(conversationId)
                ?? throw new HubException("Không tìm thấy cuộc hội thoại.");
            var staffId = CurrentUserId!.Value;

            var message = new ChatMessage
            {
                ConversationId = conv.Id,
                FromStaff = true,
                StaffId = staffId,
                Content = content,
                ImageUrl = imageUrl,
                CreatedAt = DateTime.Now
            };
            conv.AssignedStaffId ??= staffId;         // người trả lời đầu tiên phụ trách hội thoại
            conv.LastMessageAt = message.CreatedAt;
            _db.ChatMessages.Add(message);
            await _db.SaveChangesAsync();

            var staffAvatar = await _db.Users.Where(u => u.Id == staffId).Select(u => u.Avatar).FirstOrDefaultAsync();
            var dto = ChatMessageDto.From(message, Context.User?.Identity?.Name, staffAvatar);
            await Clients.Group(ConversationGroup(conv.Id)).SendAsync("ReceiveMessage", dto);
            await Clients.Group(StaffGroup).SendAsync("ReceiveMessage", dto);
            await BroadcastSummary(conv.Id);

            // Khách đã đóng web → gửi tin này qua mail (khách trả lời mail là chat tiếp được)
            _mailer.StaffReplyIfOffline(conv, Context.User?.Identity?.Name ?? "WEBIX", content, imageUrl);
        }

        [Authorize(Policy = AppPolicies.ManageOrders)]
        public async Task StaffTyping(int conversationId)
        {
            await Clients.Group(ConversationGroup(conversationId)).SendAsync("Typing", conversationId, true);
        }

        /// <summary>Đóng / mở lại hội thoại.</summary>
        [Authorize(Policy = AppPolicies.ManageOrders)]
        public async Task SetClosed(int conversationId, bool closed)
        {
            var conv = await _db.ChatConversations.FindAsync(conversationId)
                ?? throw new HubException("Không tìm thấy cuộc hội thoại.");

            bool wasOpen = conv.Status != "Closed";
            conv.Status = closed ? "Closed" : "Open";
            await _db.SaveChangesAsync();

            // Kết thúc phiên chat → gửi toàn bộ lịch sử vào mail khách (nếu có email)
            if (closed && wasOpen)
                await _mailer.SendTranscriptAsync(conv);

            await Clients.Group(ConversationGroup(conv.Id)).SendAsync("ConversationClosed", closed);
            await BroadcastSummary(conv.Id);
        }

        // ============================================
        // HÀM PHỤ
        // ============================================

        private static string Clean(string? content, bool hasImage)
        {
            content = content?.Trim() ?? "";
            if (content.Length == 0 && !hasImage) throw new HubException("Tin nhắn trống.");
            return content.Length > MaxLength ? content[..MaxLength] : content;
        }

        /// <summary>Chỉ nhận ảnh nằm trong wwwroot/uploads/chat (đã tải lên qua /Chat/Upload).</summary>
        private string? CheckImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl)) return null;
            if (!WEBIX.Controllers.ChatController.IsValidImageUrl(imageUrl, _env.WebRootPath))
                throw new HubException("Ảnh không hợp lệ, hãy tải lại ảnh.");
            return imageUrl;
        }

        /// <summary>Cuộc hội thoại gần nhất của khách đang kết nối (theo tài khoản hoặc mã khách).</summary>
        private Task<ChatConversation?> FindVisitorConversation()
        {
            if (CurrentUserId is int uid)
                return _db.ChatConversations.OrderByDescending(c => c.Id).FirstOrDefaultAsync(c => c.UserId == uid);

            var key = GuestKey;
            if (key == null) return Task.FromResult<ChatConversation?>(null);
            return _db.ChatConversations.OrderByDescending(c => c.Id).FirstOrDefaultAsync(c => c.GuestKey == key && c.UserId == null);
        }

        private async Task<ChatConversation> CreateConversation(string? guestName, string? guestEmail)
        {
            var conv = new ChatConversation { CreatedAt = DateTime.Now, LastMessageAt = DateTime.Now };

            if (CurrentUserId is int uid)
            {
                var user = await _db.Users.FindAsync(uid) ?? throw new HubException("Tài khoản không tồn tại.");
                conv.UserId = uid;
                conv.VisitorName = user.Fullname ?? user.Email;
                conv.VisitorEmail = user.Email;
            }
            else
            {
                conv.GuestKey = GuestKey ?? throw new HubException("Phiên chat không hợp lệ, hãy tải lại trang.");
                var name = guestName?.Trim();
                if (string.IsNullOrEmpty(name)) throw new HubException("Vui lòng nhập tên của bạn.");
                conv.VisitorName = name.Length > 100 ? name[..100] : name;

                var email = guestEmail?.Trim();
                conv.VisitorEmail = string.IsNullOrEmpty(email) || email.Length > 100 || !email.Contains('@') ? null : email;
            }

            _db.ChatConversations.Add(conv);
            await _db.SaveChangesAsync();
            return conv;
        }

        private Task<List<ChatMessageDto>> LoadMessages(int conversationId) =>
            _db.ChatMessages
                .Where(m => m.ConversationId == conversationId)
                .OrderByDescending(m => m.Id)
                .Take(HistorySize)
                .OrderBy(m => m.Id)
                .Select(m => new ChatMessageDto
                {
                    Id = m.Id,
                    ConversationId = m.ConversationId,
                    FromStaff = m.FromStaff,
                    StaffName = m.Staff != null ? m.Staff.Fullname : null,
                    StaffAvatar = m.Staff != null ? m.Staff.Avatar : null,
                    Content = m.Content,
                    ImageUrl = m.ImageUrl,
                    CreatedAt = m.CreatedAt
                })
                .ToListAsync();

        /// <summary>Gửi thông tin mới nhất của hội thoại cho mọi nhân viên online.</summary>
        private async Task BroadcastSummary(int conversationId)
        {
            var summary = await _db.ChatConversations
                .Where(c => c.Id == conversationId)
                .Select(ChatConversationSummary.Select)
                .FirstOrDefaultAsync();

            if (summary != null)
                await Clients.Group(StaffGroup).SendAsync("ConversationUpdated", summary);
        }
    }
}
