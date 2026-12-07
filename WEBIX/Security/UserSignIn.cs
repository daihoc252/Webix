using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using WEBIX.Models;

namespace WEBIX.Security
{
    /// <summary>
    /// Tạo cookie đăng nhập từ thông tin tài khoản.
    /// Dùng khi đăng nhập và khi người dùng đổi tên / ảnh đại diện (để menu hiện ngay thông tin mới).
    /// </summary>
    public static class UserSignIn
    {
        public const string AvatarClaim = "Avatar";

        public static ClaimsPrincipal CreatePrincipal(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Fullname ?? user.Email),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("UserId", user.Id.ToString()),
                // Vai trò dùng cho phân quyền: [Authorize(Policy = ...)] / User.IsInRole(...)
                new Claim(ClaimTypes.Role, user.Role)
            };
            if (!string.IsNullOrEmpty(user.Avatar))
                claims.Add(new Claim(AvatarClaim, user.Avatar));

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }

        public static Task SignInAsync(HttpContext http, User user) =>
            http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, CreatePrincipal(user));

        /// <summary>Ảnh đại diện của người đang đăng nhập (null nếu chưa có).</summary>
        public static string? GetAvatar(this ClaimsPrincipal user) => user.FindFirst(AvatarClaim)?.Value;
    }
}
