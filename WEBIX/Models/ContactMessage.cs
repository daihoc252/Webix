using System;
using System.ComponentModel.DataAnnotations;

namespace WEBIX.Models;

// Tin nhắn khách gửi từ trang Liên hệ (bảng ContactMessages — database/05_lien_he.sql)
public partial class ContactMessage
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string Name { get; set; } = null!;

    [StringLength(100)]
    public string Email { get; set; } = null!;

    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(30)]
    public string Topic { get; set; } = null!;        // xem Helpers/ContactTopic.cs

    [StringLength(2000)]
    public string Message { get; set; } = null!;

    public int? UserId { get; set; }                  // có nếu khách đã đăng nhập khi gửi

    public DateTime CreatedAt { get; set; }

    public bool IsHandled { get; set; }

    public int? HandledById { get; set; }

    public virtual User? HandledBy { get; set; }
}
