using System;
using System.ComponentModel.DataAnnotations;

namespace WEBIX.Models;

// Một tin nhắn trong cuộc hội thoại chat (bảng ChatMessages)
public partial class ChatMessage
{
    [Key]
    public int Id { get; set; }

    public int ConversationId { get; set; }

    public bool FromStaff { get; set; }               // true = nhân viên gửi, false = khách gửi

    public int? StaffId { get; set; }

    [StringLength(1000)]
    public string Content { get; set; } = null!;     // có thể rỗng nếu tin chỉ có ảnh

    [StringLength(300)]
    public string? ImageUrl { get; set; }             // ảnh đính kèm: /uploads/chat/xxx.jpg

    public DateTime CreatedAt { get; set; }

    public bool IsRead { get; set; }                  // bên nhận đã đọc chưa

    public virtual ChatConversation Conversation { get; set; } = null!;

    public virtual User? Staff { get; set; }
}
