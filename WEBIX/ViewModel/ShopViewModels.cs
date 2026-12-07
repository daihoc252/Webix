using System.ComponentModel.DataAnnotations;
using WEBIX.Models;

namespace WEBIX.ViewModel
{
    // ============================================
    // Giỏ hàng, thanh toán, đơn hàng của khách
    // (Controllers/CartController.cs, CheckoutController.cs, OrderController.cs)
    // ============================================

    /// <summary>Một dòng trong giỏ hàng (giá đã tính theo giấy phép).</summary>
    public class CartLine
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = "";
        public string? Image { get; set; }
        public string? Category { get; set; }
        public string? Technology { get; set; }
        public decimal BasePrice { get; set; }       // giá cá nhân
        public string License { get; set; } = Helpers.License.Personal;
        public decimal Price { get; set; }           // giá theo giấy phép đã chọn
        public bool AlreadyOwned { get; set; }       // khách đã mua template này trước đó
    }

    public class CartViewModel
    {
        public List<CartLine> Lines { get; set; } = new();
        public decimal Total => Lines.Sum(l => l.Price);
    }

    /// <summary>Trang thanh toán: thông tin khách + phương thức thanh toán.</summary>
    public class CheckoutViewModel
    {
        public List<CartLine> Lines { get; set; } = new();
        public decimal Total => Lines.Sum(l => l.Price);

        [Display(Name = "Họ tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Tối đa 100 ký tự")]
        public string CustomerName { get; set; } = "";

        [Display(Name = "Email nhận file")]
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(100, ErrorMessage = "Tối đa 100 ký tự")]
        public string CustomerEmail { get; set; } = "";

        [Display(Name = "Số điện thoại")]
        [RegularExpression(@"^[0-9 +().-]{8,20}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? Phone { get; set; }

        [Display(Name = "Ghi chú")]
        [StringLength(500, ErrorMessage = "Tối đa 500 ký tự")]
        public string? Note { get; set; }

        [Display(Name = "Phương thức thanh toán")]
        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán")]
        public string PaymentMethod { get; set; } = "BankTransfer";

        public bool AcceptTerms { get; set; }        // kiểm tra trong CheckoutController
    }

    /// <summary>Thông tin nhận tiền (appsettings.json → "Payment"). Hãy thay bằng tài khoản thật.</summary>
    public class PaymentSettings
    {
        public string BankName { get; set; } = "";
        public string BankCode { get; set; } = "";       // mã ngân hàng cho mã QR VietQR: VCB, MB, TCB, ACB, ICB, BIDV...
        public string AccountNumber { get; set; } = "";
        public string AccountHolder { get; set; } = "";
        public string MomoPhone { get; set; } = "";
        public string MomoName { get; set; } = "";

        // Khóa API của SePay (sepay.vn) để kiểm tra webhook báo tiền vào là thật. Đặt trong .env: Payment__SePayApiKey
        public string SePayApiKey { get; set; } = "";
    }

    /// <summary>Trang chi tiết đơn của khách + trang đặt hàng thành công.</summary>
    public class CustomerOrderViewModel
    {
        public Order Order { get; set; } = null!;
        public PaymentSettings Payment { get; set; } = new();

        // Link tải theo mã sản phẩm (chỉ có khi đơn đã hoàn tất)
        public Dictionary<int, string> Downloads { get; set; } = new();
    }
}
