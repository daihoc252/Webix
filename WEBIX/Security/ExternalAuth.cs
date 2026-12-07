namespace WEBIX.Security
{
    /// <summary>
    /// Đăng nhập bằng Google (Program.cs + AccountController.ExternalLogin/ExternalCallback).
    /// Google trả thông tin về → lưu tạm trong cookie "External" (10 phút) → web tìm/tạo tài khoản
    /// rồi đăng nhập bằng cookie chính như đăng nhập thường.
    /// Chỉ bật khi .env có Authentication__Google__ClientId và Authentication__Google__ClientSecret.
    /// </summary>
    public static class ExternalAuth
    {
        public const string Scheme = "External";
        public const string Google = "Google";
    }
}
