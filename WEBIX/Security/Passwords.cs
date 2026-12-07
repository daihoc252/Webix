using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;

namespace WEBIX.Security
{
    /// <summary>
    /// Mật khẩu được BĂM bằng PasswordHasher của ASP.NET Core (PBKDF2 + salt ngẫu nhiên, 100.000 vòng),
    /// không lưu dạng chữ thường. Lộ database cũng không đọc ngược ra mật khẩu được.
    ///
    /// Users.Password = "" nghĩa là tài khoản chỉ đăng nhập bằng Google (chưa đặt mật khẩu).
    /// Mật khẩu cũ dạng chữ thường (trước khi có file này) được tự băm lại lúc web khởi động (MigrateLegacyAsync).
    /// </summary>
    public static class Passwords
    {
        public enum Result { Ok, Wrong, NoPassword }

        private static readonly PasswordHasher<User> Hasher = new();

        public static string Hash(string password) => Hasher.HashPassword(null!, password.Trim());

        public static bool HasPassword(User user) => !string.IsNullOrEmpty(user.Password);

        public static Result Verify(User user, string? password)
        {
            if (!HasPassword(user)) return Result.NoPassword;
            if (string.IsNullOrEmpty(password)) return Result.Wrong;

            if (!IsHashed(user.Password))   // phòng khi còn sót mật khẩu cũ chưa băm
                return user.Password == password.Trim() ? Result.Ok : Result.Wrong;

            return Hasher.VerifyHashedPassword(user, user.Password, password.Trim()) == PasswordVerificationResult.Failed
                ? Result.Wrong : Result.Ok;
        }

        /// <summary>Chuỗi băm PasswordHasher (định dạng V3) luôn bắt đầu bằng "AQAAAA" và dài 84 ký tự.</summary>
        public static bool IsHashed(string? stored) => stored != null && stored.Length >= 80 && stored.StartsWith("AQAAAA");

        /// <summary>Băm lại mọi mật khẩu còn ở dạng chữ thường. Gọi 1 lần lúc web khởi động (Program.cs).</summary>
        public static async Task<int> MigrateLegacyAsync(WebixdbContext db)
        {
            var legacy = (await db.Users.Where(u => u.Password != "").ToListAsync())
                .Where(u => !IsHashed(u.Password)).ToList();
            foreach (var u in legacy) u.Password = Hash(u.Password);
            if (legacy.Count > 0) await db.SaveChangesAsync();
            return legacy.Count;
        }
    }
}
