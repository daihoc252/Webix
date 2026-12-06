using System.ComponentModel.DataAnnotations;

namespace WEBIX.ViewModel.Admin
{
    /// <summary>
    /// Form tạo / sửa tài khoản nhân viên (Admin gốc dùng).
    /// Id = null → đang tạo mới; có Id → đang sửa.
    /// </summary>
    public class StaffFormViewModel
    {
        public int? Id { get; set; }

        [Display(Name = "Họ tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Tối đa 100 ký tự")]
        public string Fullname { get; set; } = "";

        [Display(Name = "Email đăng nhập")]
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(100)]
        public string Email { get; set; } = "";

        // Tạo mới: bắt buộc. Sửa: để trống = giữ mật khẩu cũ (kiểm tra trong controller)
        [Display(Name = "Mật khẩu")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        public string? Password { get; set; }

        [Display(Name = "Nhập lại mật khẩu")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Mật khẩu nhập lại không khớp")]
        public string? ConfirmPassword { get; set; }

        [Display(Name = "Vai trò")]
        [Required(ErrorMessage = "Vui lòng chọn vai trò")]
        public string Role { get; set; } = "";

        [Display(Name = "Cho phép đăng nhập")]
        public bool IsActive { get; set; } = true;

        public bool IsEdit => Id.HasValue;
    }
}
