using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBIX.Models;

// Chi tiết đơn hàng: lưu lại tên + giá lúc mua (bảng OrderDetails)
public partial class OrderDetail
{
    [Key]
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int? ProductId { get; set; }                // NULL nếu sản phẩm đã bị xóa

    [StringLength(200)]
    public string ProductName { get; set; } = null!;

    [Column(TypeName = "decimal(18, 0)")]
    public decimal Price { get; set; }

    public int Quantity { get; set; } = 1;

    [StringLength(20)]
    public string License { get; set; } = "personal";   // xem Helpers/License.cs

    public virtual Order Order { get; set; } = null!;

    public virtual Product? Product { get; set; }
}
