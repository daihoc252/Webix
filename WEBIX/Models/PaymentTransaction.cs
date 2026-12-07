using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBIX.Models;

// Giao dịch tiền vào do ngân hàng báo về (bảng PaymentTransactions — database/10_thanh_toan_tu_dong.sql)
public partial class PaymentTransaction
{
    public const string Matched = "Matched";         // khớp đơn → đã tự xác nhận
    public const string Underpaid = "Underpaid";     // khớp đơn nhưng chuyển thiếu
    public const string NoOrder = "NoOrder";         // nội dung không có mã đơn hợp lệ
    public const string AlreadyPaid = "AlreadyPaid"; // đơn đã thanh toán / hoàn tất từ trước

    [Key]
    public int Id { get; set; }

    [StringLength(20)]
    public string Provider { get; set; } = null!;

    [StringLength(50)]
    public string ProviderTxnId { get; set; } = null!;

    [StringLength(50)]
    public string? Gateway { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal Amount { get; set; }

    [StringLength(500)]
    public string? Content { get; set; }

    [StringLength(100)]
    public string? ReferenceCode { get; set; }

    public DateTime? TransactionAt { get; set; }

    public int? OrderId { get; set; }

    [StringLength(20)]
    public string Result { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Order? Order { get; set; }
}
