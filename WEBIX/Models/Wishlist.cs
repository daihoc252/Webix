using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBIX.Models;

// Một template khách đã bấm ♥ (bảng Wishlists — database/13_yeu_thich.sql). Khóa chính: (UserId, ProductId).
public partial class Wishlist
{
    public int UserId { get; set; }

    public int ProductId { get; set; }

    public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(ProductId))]
    public virtual Product Product { get; set; } = null!;
}
