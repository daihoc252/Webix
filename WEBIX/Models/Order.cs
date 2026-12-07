using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBIX.Models;

// Đơn hàng (bảng Orders — database/03_don_hang.sql)
public partial class Order
{
    [Key]
    public int Id { get; set; }

    [StringLength(20)]
    public string Code { get; set; } = null!;          // mã đơn, ví dụ WX0001

    public int UserId { get; set; }                    // khách đặt đơn

    [StringLength(100)]
    public string CustomerName { get; set; } = null!;

    [StringLength(100)]
    public string CustomerEmail { get; set; } = null!; // email nhận link tải

    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }                  // ghi chú của khách

    [StringLength(30)]
    public string PaymentMethod { get; set; } = "BankTransfer";

    [Column(TypeName = "decimal(18, 0)")]
    public decimal Total { get; set; }

    [StringLength(20)]
    public string Status { get; set; } = "Pending";    // xem Helpers/OrderStatus.cs

    public DateTime CreatedAt { get; set; }

    public int? HandledById { get; set; }              // nhân viên xử lý gần nhất

    [StringLength(500)]
    public string? StaffNote { get; set; }             // ghi chú nội bộ

    public virtual User User { get; set; } = null!;

    public virtual User? HandledBy { get; set; }

    public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
}
