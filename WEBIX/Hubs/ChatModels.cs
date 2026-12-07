using System.Collections.Concurrent;
using System.Linq.Expressions;
using WEBIX.Models;

namespace WEBIX.Hubs
{
    // ============================================
    // Dữ liệu gửi qua SignalR giữa server và trình duyệt (tự đổi sang JSON)
    // ============================================

    /// <summary>Một tin nhắn hiển thị trong khung chat.</summary>
    public class ChatMessageDto
    {
        public int Id { get; set; }
        public int ConversationId { get; set; }
        public bool FromStaff { get; set; }
        public string? StaffName { get; set; }
        public string? StaffAvatar { get; set; }
        public string Content { get; set; } = "";
        public string? ImageUrl { get; set; }
        public DateTime CreatedAt { get; set; }

        public static ChatMessageDto From(ChatMessage m, string? staffName, string? staffAvatar = null) => new()
        {
            Id = m.Id,
            ConversationId = m.ConversationId,
            FromStaff = m.FromStaff,
            StaffName = staffName,
            StaffAvatar = staffAvatar,
            Content = m.Content,
            ImageUrl = m.ImageUrl,
            CreatedAt = m.CreatedAt
        };
    }

    /// <summary>Một dòng trong danh sách hội thoại của nhân viên.</summary>
    public class ChatConversationSummary
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Email { get; set; }
        public string? Avatar { get; set; }           // ảnh đại diện nếu khách có tài khoản
        public int? UserId { get; set; }
        public bool IsGuest => UserId == null;
        public string Status { get; set; } = "Open";
        public DateTime LastAt { get; set; }
        public string? LastMessage { get; set; }
        public bool LastFromStaff { get; set; }
        public int Unread { get; set; }               // tin của khách nhân viên chưa đọc
        public string? StaffName { get; set; }        // nhân viên đang hỗ trợ

        /// <summary>Câu truy vấn dùng chung cho ChatHub và trang /Admin/Chat.</summary>
        public static readonly Expression<Func<ChatConversation, ChatConversationSummary>> Select = c => new ChatConversationSummary
        {
            Id = c.Id,
            Name = c.VisitorName,
            Email = c.VisitorEmail,
            Avatar = c.User != null ? c.User.Avatar : null,
            UserId = c.UserId,
            Status = c.Status,
            LastAt = c.LastMessageAt,
            LastMessage = c.Messages.OrderByDescending(m => m.Id).Select(m => m.Content != "" ? m.Content : "[Hình ảnh]").FirstOrDefault(),
            LastFromStaff = c.Messages.OrderByDescending(m => m.Id).Select(m => m.FromStaff).FirstOrDefault(),
            Unread = c.Messages.Count(m => !m.FromStaff && !m.IsRead),
            StaffName = c.AssignedStaff != null ? c.AssignedStaff.Fullname : null
        };
    }

    /// <summary>Kết quả khi ô chat của khách kết nối.</summary>
    public class ChatCustomerSession
    {
        public bool HasConversation { get; set; }
        public bool NeedsName { get; set; }           // khách vãng lai chưa từng chat → hỏi tên
        public bool IsClosed { get; set; }
        public bool StaffOnline => Staff.Count > 0;
        public List<ChatStaffInfo> Staff { get; set; } = new();   // nhân viên đang trực (hiện avatar)
        public int Unread { get; set; }               // tin nhân viên gửi mà khách chưa đọc
        public List<ChatMessageDto> Messages { get; set; } = new();
    }

    /// <summary>
    /// Theo dõi nhân viên tư vấn đang online (đang mở trang quản trị).
    /// Đăng ký dạng Singleton: dùng chung cho cả ứng dụng.
    /// </summary>
    public class ChatPresence
    {
        // Mỗi tab trình duyệt là 1 kết nối; 1 nhân viên có thể mở nhiều tab
        private readonly ConcurrentDictionary<string, ChatStaffInfo> _connections = new();

        public bool Any => !_connections.IsEmpty;

        /// <summary>Danh sách nhân viên đang trực (mỗi người 1 lần).</summary>
        public List<ChatStaffInfo> Staff => _connections.Values
            .GroupBy(s => s.Id).Select(g => g.First())
            .OrderBy(s => s.Name).ToList();

        private int CountOf(int userId) => _connections.Values.Count(s => s.Id == userId);

        /// <summary>Thêm kết nối. Trả về true nếu nhân viên này vừa mới online (tab đầu tiên).</summary>
        public bool Add(string connectionId, int userId, string name, string? avatar)
        {
            bool isNew = CountOf(userId) == 0;
            _connections[connectionId] = new ChatStaffInfo { Id = userId, Name = name, Avatar = avatar };
            return isNew;
        }

        /// <summary>Bỏ kết nối. Trả về true nếu nhân viên này vừa offline hẳn (đóng tab cuối).</summary>
        public bool Remove(string connectionId)
        {
            _customers.TryRemove(connectionId, out _);
            return _connections.TryRemove(connectionId, out var info) && CountOf(info.Id) == 0;
        }

        // ----- Khách đang mở ô chat (để biết có cần gửi mail khi nhân viên trả lời không) -----
        private readonly ConcurrentDictionary<string, int> _customers = new();          // kết nối → mã hội thoại
        private readonly ConcurrentDictionary<int, DateTime> _lastReplyMail = new();     // hội thoại → lần gửi mail gần nhất

        public void WatchConversation(string connectionId, int conversationId) => _customers[connectionId] = conversationId;

        public bool IsCustomerOnline(int conversationId) => _customers.Values.Contains(conversationId);

        /// <summary>
        /// Khách offline mà nhân viên nhắn liền nhiều tin → chỉ gửi 1 mail mỗi {gap}, tránh spam hộp thư khách.
        /// Trả về true nếu được gửi lúc này.
        /// </summary>
        public bool TryClaimReplyMail(int conversationId, TimeSpan gap)
        {
            var now = DateTime.UtcNow;
            while (true)
            {
                if (!_lastReplyMail.TryGetValue(conversationId, out var last))
                {
                    if (_lastReplyMail.TryAdd(conversationId, now)) return true;
                    continue;
                }
                if (now - last < gap) return false;
                if (_lastReplyMail.TryUpdate(conversationId, now, last)) return true;
            }
        }

        /// <summary>Khách vừa nhắn lại (trên web hoặc qua mail) → lần sau nhân viên trả lời lại được gửi mail ngay.</summary>
        public void ResetReplyMail(int conversationId) => _lastReplyMail.TryRemove(conversationId, out _);
    }

    /// <summary>Nhân viên đang trực, hiện thành avatar trên ô chat của khách.</summary>
    public class ChatStaffInfo
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Avatar { get; set; }
    }
}
