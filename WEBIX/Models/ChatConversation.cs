using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WEBIX.Models;

// Cuộc hội thoại chat trực tuyến (bảng ChatConversations — database/06_chat.sql)
public partial class ChatConversation
{
    [Key]
    public int Id { get; set; }

    public int? UserId { get; set; }                  // khách đã đăng nhập

    [StringLength(36)]
    public string? GuestKey { get; set; }             // khách vãng lai: mã ngẫu nhiên ở trình duyệt

    [StringLength(100)]
    public string VisitorName { get; set; } = null!;

    [StringLength(100)]
    public string? VisitorEmail { get; set; }

    [StringLength(10)]
    public string Status { get; set; } = "Open";      // Open / Closed

    public int? AssignedStaffId { get; set; }         // nhân viên đang hỗ trợ

    public DateTime CreatedAt { get; set; }

    public DateTime LastMessageAt { get; set; }

    public virtual User? AssignedStaff { get; set; }

    public virtual User? User { get; set; }           // khách có tài khoản (null = khách vãng lai)

    public virtual ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
