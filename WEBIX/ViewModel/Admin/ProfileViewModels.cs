using System.ComponentModel.DataAnnotations;

namespace WEBIX.ViewModel.Admin
{
    // Trang "Tài khoản của tôi" trong admin
    public class ProfileViewModel
    {
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public string? Avatar { get; set; }
        public ProfileInfoForm Info { get; set; } = new();
        public ChangePasswordForm Password { get; set; } = new();
    }

    public class ProfileInfoForm
    {
        [Display(Name = "Họ tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Tối đa 100 ký tự")]
        public string Fullname { get; set; } = "";
    }

    public class ChangePasswordForm
    {
        [Display(Name = "Mật khẩu hiện tại")]
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = "";

        [Display(Name = "Mật khẩu mới")]
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";

        [Display(Name = "Nhập lại mật khẩu mới")]
        [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu nhập lại không khớp")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";
    }
}
