using WEBIX.ViewModel.Admin;

namespace WEBIX.ViewModel
{
    // Trang "Tài khoản của tôi" của khách hàng (Views/Account/Profile.cshtml)
    // Dùng lại form đổi tên / đổi mật khẩu của trang admin (ViewModel/Admin/ProfileViewModels.cs)
    public class AccountProfileViewModel
    {
        public string Email { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Avatar { get; set; }
        public int OrderCount { get; set; }
        public bool HasPassword { get; set; } = true;   // false = tài khoản Google chưa đặt mật khẩu
        public ProfileInfoForm Info { get; set; } = new();
        public ChangePasswordForm Password { get; set; } = new();
    }
}
