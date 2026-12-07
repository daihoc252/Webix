using System.ComponentModel.DataAnnotations;
using WEBIX.Models;

namespace WEBIX.ViewModel.Admin
{
    // Một dòng trong bảng khách hàng
    public class CustomerRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string? Avatar { get; set; }
        public bool IsActive { get; set; }
        public int Orders { get; set; }
        public decimal Spent { get; set; }          // tổng tiền các đơn đã thanh toán / hoàn tất
        public DateTime? LastOrderAt { get; set; }
    }

    // Trang chi tiết khách hàng
    public class CustomerDetailViewModel
    {
        public User Customer { get; set; } = null!;
        public List<Order> Orders { get; set; } = new();
        public decimal Spent { get; set; }
        public ResetPasswordViewModel ResetPassword { get; set; } = new();
    }

    // Form đặt lại mật khẩu cho khách
    public class ResetPasswordViewModel
    {
        [Display(Name = "Mật khẩu mới")]
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";
    }
}
