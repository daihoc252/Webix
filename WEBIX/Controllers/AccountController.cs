using WEBIX.Localization;
using Microsoft.Extensions.Localization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.Services;
using WEBIX.Services.Mail;
using WEBIX.ViewModel;
using WEBIX.ViewModel.Admin;

namespace WEBIX.Controllers
{
    public class AccountController : Controller
    {
        // Bộ dịch (Resources/en.json): chữ tiếng Việt → tiếng Anh khi khách chọn English
        private IStringLocalizer _t => HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

        private const long AvatarMaxBytes = 2 * 1024 * 1024;   // 2 MB

        private readonly WebixdbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly EmailQueue _mail;
        private readonly OrderWorkflow _workflow;       // chỉ dùng BaseUrl() để tạo link trong mail
        private readonly ITimeLimitedDataProtector _confirmTokens;
        private readonly ITimeLimitedDataProtector _resetTokens;
        private const int ResetLinkMinutes = 30;
        private readonly IMemoryCache _cache;
        private readonly WishlistStore _wishlist;

        public AccountController(WebixdbContext context, IWebHostEnvironment env, EmailQueue mail, OrderWorkflow workflow,
                                 IDataProtectionProvider protection, IMemoryCache cache,
                                 WishlistStore wishlist)
        {
            _context = context;
            _env = env;
            _mail = mail;
            _workflow = workflow;
            // Link xác nhận email: mã hóa "id|email" kèm hạn dùng, không ai tự tạo được link giả
            _confirmTokens = protection.CreateProtector("WEBIX.ConfirmEmail").ToTimeLimitedDataProtector();
            // Link đặt lại mật khẩu: "id|email|dấu mật khẩu hiện tại" → đổi mật khẩu xong link cũ tự hết hiệu lực
            _resetTokens = protection.CreateProtector("WEBIX.ResetPassword").ToTimeLimitedDataProtector();
            _cache = cache;
            _wishlist = wishlist;
        }

        // GET: /Account/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? email)
        {
            // Sau khi đặt lại mật khẩu: điền sẵn email
            return View(string.IsNullOrEmpty(email) ? null : new LoginViewModel { Email = email });
        }

        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email.Trim());

            if (user == null)
            {
                ModelState.AddModelError("Email", _t["Tài khoản không tồn tại"].Value);
                return View(model);
            }

            switch (Passwords.Verify(user, model.Password))   // so với chuỗi băm (Security/Passwords.cs)
            {
                case Passwords.Result.NoPassword:
                    ModelState.AddModelError("Password", _t["Tài khoản này đăng nhập bằng Google. Bấm nút “Tiếp tục với Google” bên dưới."].Value);
                    return View(model);
                case Passwords.Result.Wrong:
                    ModelState.AddModelError("Password", _t["Mật khẩu không đúng"].Value);
                    return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError("Email", _t["Tài khoản này đã bị khóa. Vui lòng liên hệ quản trị viên."].Value);
                return View(model);
            }

            if (!user.EmailConfirmed)
            {
                ModelState.AddModelError("Email", _t["Email chưa được xác nhận. Mở mail WEBIX gửi lúc đăng ký và bấm “Xác nhận email”."].Value);
                ViewBag.UnconfirmedEmail = user.Email;    // hiện nút "Gửi lại mail xác nhận"
                return View(model);
            }

            return await FinishSignIn(user, returnUrl);
        }

        /// <summary>Tạo cookie đăng nhập rồi chuyển trang (dùng chung cho mật khẩu, Google, xác nhận email).</summary>
        private async Task<IActionResult> FinishSignIn(User user, string? returnUrl)
        {
            await UserSignIn.SignInAsync(HttpContext, user);

            // Template đã ♥ lúc chưa đăng nhập (cookie) → chuyển vào tài khoản
            await _wishlist.MergeGuestAsync(user.Id);

            // Quay lại trang đang định vào (ví dụ /Admin) nếu là link nội bộ
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // Nhân viên vào thẳng trang quản trị, khách hàng về trang chủ
            if (AppRoles.IsStaff(user.Role))
            {
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }

            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Register
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user != null && (user.EmailConfirmed || user.GoogleId != null))
            {
                ModelState.AddModelError("Email", _t["Email này đã được đăng ký"].Value);
                return View(model);
            }

            if (user == null)
            {
                user = new User
                {
                    Email = email,
                    IsAdmin = false,
                    Role = AppRoles.Customer,
                    IsActive = true
                };
                _context.Users.Add(user);
            }
            // Đã đăng ký mà chưa xác nhận (gõ nhầm, mất mail...) → cho đăng ký lại, gửi mail mới
            user.Fullname = model.Fullname.Trim();
            user.Password = Passwords.Hash(model.Password);
            user.EmailConfirmed = false;          // phải bấm link trong mail mới đăng nhập được
            await _context.SaveChangesAsync();

            SendConfirmation(user);
            TempData["PendingEmail"] = user.Email;
            return RedirectToAction(nameof(CheckEmail));
        }

        // ============================================
        // XÁC NHẬN EMAIL (đăng ký bằng email thật)
        // ============================================

        private void SendConfirmation(User user)
        {
            var token = _confirmTokens.Protect($"{user.Id}|{user.Email}", TimeSpan.FromHours(24));
            var link = $"{_workflow.BaseUrl()}{Url.Action(nameof(ConfirmEmail), new { token })}";
            _mail.Enqueue(EmailTemplates.ConfirmEmail(user.Fullname ?? user.Email, user.Email, link, _workflow.BaseUrl()));
        }

        // GET: /Account/CheckEmail — "Kiểm tra hộp thư của bạn"
        [HttpGet]
        [AllowAnonymous]
        public IActionResult CheckEmail()
        {
            var email = TempData["PendingEmail"] as string;
            if (email == null) return RedirectToAction(nameof(Login));
            TempData.Keep("PendingEmail");               // F5 vẫn hiện được
            return View(model: email);
        }

        // POST: /Account/ResendConfirmation — gửi lại mail xác nhận (mỗi email tối đa 1 lần / 60 giây)
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmation(string? email)
        {
            email = email?.Trim() ?? "";
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user != null && !user.EmailConfirmed && !_cache.TryGetValue("confirm-mail:" + email, out _))
            {
                _cache.Set("confirm-mail:" + email, true, TimeSpan.FromSeconds(60));
                SendConfirmation(user);
            }

            TempData["PendingEmail"] = email;
            TempData["Success"] = _t["Đã gửi lại mail xác nhận (nếu chưa thấy, đợi 1 phút rồi thử lại)."].Value;
            return RedirectToAction(nameof(CheckEmail));
        }

        // ============================================
        // QUÊN MẬT KHẨU
        //   1. /Account/ForgotPassword : nhập email → gửi mail có link (30 phút, dùng 1 lần)
        //   2. /Account/ResetPassword  : mở link → nhập mật khẩu mới → về trang đăng nhập
        // ============================================

        // GET: /Account/ForgotPassword
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword(string? email)
        {
            return View(new ForgotPasswordViewModel { Email = email ?? "" });
        }

        // POST: /Account/ForgotPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var email = model.Email.Trim();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            // Chỉ gửi khi tài khoản tồn tại và chưa bị khóa; mỗi email tối đa 1 mail / 60 giây.
            // Dù có gửi hay không, trang kết quả vẫn giống nhau → người lạ không dò được email nào đã đăng ký.
            if (user != null && user.IsActive && !_cache.TryGetValue("reset-mail:" + email, out _))
            {
                _cache.Set("reset-mail:" + email, true, TimeSpan.FromSeconds(60));
                var token = _resetTokens.Protect($"{user.Id}|{user.Email}|{PasswordStamp(user)}", TimeSpan.FromMinutes(ResetLinkMinutes));
                var link = $"{_workflow.BaseUrl()}{Url.Action(nameof(ResetPassword), new { token })}";
                _mail.Enqueue(EmailTemplates.ResetPassword(user.Fullname ?? user.Email, user.Email, link, ResetLinkMinutes, _workflow.BaseUrl()));
            }

            TempData["ResetEmail"] = email;
            return RedirectToAction(nameof(ForgotPasswordSent));
        }

        // GET: /Account/ForgotPasswordSent — "Kiểm tra hộp thư"
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPasswordSent()
        {
            var email = TempData["ResetEmail"] as string;
            if (email == null) return RedirectToAction(nameof(ForgotPassword));
            TempData.Keep("ResetEmail");
            ViewBag.Minutes = ResetLinkMinutes;
            return View(model: email);
        }

        // GET: /Account/ResetPassword?token=... — link trong mail
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword(string? token)
        {
            if (await UserFromResetToken(token) == null) return View("ResetPasswordFailed");
            return View(new ResetForgotPasswordViewModel { Token = token! });
        }

        // POST: /Account/ResetPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetForgotPasswordViewModel model)
        {
            var user = await UserFromResetToken(model.Token);
            if (user == null) return View("ResetPasswordFailed");
            if (!ModelState.IsValid) return View(model);

            user.Password = Passwords.Hash(model.Password);
            user.EmailConfirmed = true;        // bấm được link trong mail = email đúng là của họ
            await _context.SaveChangesAsync();

            // Đang đăng nhập ở trình duyệt này (tài khoản khác hoặc chính nó) → đăng xuất để đăng nhập lại bằng mật khẩu mới
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            TempData["Success"] = _t["Đã đặt mật khẩu mới. Đăng nhập lại bằng mật khẩu vừa tạo nhé."].Value;
            return RedirectToAction(nameof(Login), new { email = user.Email });
        }

        /// <summary>Dấu của mật khẩu hiện tại (16 ký tự). Mật khẩu đổi → dấu đổi → link đặt lại cũ hết dùng được.</summary>
        private static string PasswordStamp(User user)
        {
            var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("reset:" + user.Password));
            return Convert.ToHexString(hash, 0, 8);
        }

        /// <summary>Giải link đặt lại mật khẩu. Trả về null nếu link sai, quá hạn, đã dùng rồi hoặc tài khoản bị khóa.</summary>
        private async Task<User?> UserFromResetToken(string? token)
        {
            try
            {
                var parts = _resetTokens.Unprotect(token ?? "").Split('|', 3);
                if (parts.Length != 3 || !int.TryParse(parts[0], out var id)) return null;

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.Email == parts[1]);
                if (user == null || !user.IsActive) return null;

                var stamp = PasswordStamp(user);
                return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.ASCII.GetBytes(stamp), System.Text.Encoding.ASCII.GetBytes(parts[2])) ? user : null;
            }
            catch (System.Security.Cryptography.CryptographicException)   // link sai hoặc quá hạn
            {
                return null;
            }
        }

        // GET: /Account/ConfirmEmail?token=... — link trong mail
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(string? token)
        {
            User? user = null;
            try
            {
                var parts = _confirmTokens.Unprotect(token ?? "").Split('|', 2);
                if (int.TryParse(parts[0], out var id))
                    user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.Email == parts[1]);
            }
            catch (System.Security.Cryptography.CryptographicException) { }   // link sai hoặc đã quá 24 giờ

            if (user == null)
                return View("ConfirmEmailFailed");

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                await _context.SaveChangesAsync();
            }
            if (!user.IsActive) return View("ConfirmEmailFailed");

            TempData["Success"] = _t["Xác nhận email thành công. Chào mừng bạn đến với WEBIX!"].Value;
            return await FinishSignIn(user, null);
        }

        // ============================================
        // ĐĂNG NHẬP BẰNG GOOGLE
        // ============================================

        // POST: /Account/ExternalLogin — nút "Tiếp tục với Google" → chuyển sang trang đăng nhập của Google
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExternalLogin(string provider, string? returnUrl,
                                                       [FromServices] IAuthenticationSchemeProvider schemes)
        {
            if (provider != ExternalAuth.Google || await schemes.GetSchemeAsync(provider) == null)
            {
                TempData["Error"] = _t["Đăng nhập bằng Google chưa được bật."].Value;
                return RedirectToAction(nameof(Login));
            }

            var props = new AuthenticationProperties
            {
                RedirectUri = Url.Action(nameof(ExternalCallback), new { returnUrl })
            };
            return Challenge(props, provider);
        }

        // GET: /Account/ExternalCallback — Google đăng nhập xong quay về đây
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ExternalCallback(string? returnUrl)
        {
            var result = await HttpContext.AuthenticateAsync(ExternalAuth.Scheme);
            await HttpContext.SignOutAsync(ExternalAuth.Scheme);   // xóa cookie tạm

            var googleId = result.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var email = result.Principal?.FindFirstValue(ClaimTypes.Email)?.Trim();
            if (!result.Succeeded || string.IsNullOrEmpty(googleId) || string.IsNullOrEmpty(email))
            {
                TempData["Error"] = _t["Không đăng nhập được bằng Google, vui lòng thử lại."].Value;
                return RedirectToAction(nameof(Login));
            }

            // Đã liên kết trước đó → theo GoogleId; chưa → theo email (Google đã xác minh email này)
            var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId)
                    ?? await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                var name = result.Principal!.FindFirstValue(ClaimTypes.Name);
                user = new User
                {
                    Email = email,
                    Fullname = string.IsNullOrWhiteSpace(name) ? email : name.Trim(),
                    Password = "",                     // chưa có mật khẩu, đặt sau ở trang Tài khoản
                    Role = AppRoles.Customer,
                    IsActive = true
                };
                _context.Users.Add(user);
            }
            user.GoogleId = googleId;
            user.EmailConfirmed = true;
            await _context.SaveChangesAsync();

            if (!user.IsActive)
            {
                TempData["Error"] = _t["Tài khoản này đã bị khóa. Vui lòng liên hệ quản trị viên."].Value;
                return RedirectToAction(nameof(Login));
            }
            return await FinishSignIn(user, returnUrl);
        }

        // POST: /Account/Logout
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/AccessDenied
        // Đã đăng nhập nhưng không đủ quyền (ví dụ tài khoản thường vào /Admin)
        public IActionResult AccessDenied()
        {
            Response.StatusCode = 403;
            return View();
        }
        // ============================================
        // TÀI KHOẢN CỦA TÔI (khách hàng). Nhân viên dùng /Admin/Profile.
        // ============================================

        // GET: /Account/Profile
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            if (User.IsStaff()) return RedirectToAction("Index", "Profile", new { area = "Admin" });

            var user = await CurrentUser();
            if (user == null) return Challenge();
            return View(await BuildProfile(user));
        }

        // POST: /Account/UpdateInfo
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInfo([Bind(Prefix = "Info")] ProfileInfoForm form)
        {
            var user = await CurrentUser();
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
            {
                var model = await BuildProfile(user);
                model.Info = form;
                return View(nameof(Profile), model);
            }

            user.Fullname = form.Fullname.Trim();
            await _context.SaveChangesAsync();
            await UserSignIn.SignInAsync(HttpContext, user);     // tên mới hiện ngay trên menu

            TempData["Success"] = _t["Đã cập nhật họ tên."].Value;
            return RedirectToAction(nameof(Profile));
        }

        // POST: /Account/ChangePassword
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordForm form)
        {
            var user = await CurrentUser();
            if (user == null) return Challenge();

            // Tài khoản Google chưa có mật khẩu: đặt mới, không cần nhập mật khẩu hiện tại
            bool hadPassword = Passwords.HasPassword(user);
            if (!hadPassword) ModelState.Remove("Password.CurrentPassword");
            else if (ModelState.IsValid && Passwords.Verify(user, form.CurrentPassword) != Passwords.Result.Ok)
                ModelState.AddModelError("Password.CurrentPassword", _t["Mật khẩu hiện tại không đúng"].Value);

            if (!ModelState.IsValid)
                return View(nameof(Profile), await BuildProfile(user));

            user.Password = Passwords.Hash(form.NewPassword);
            await _context.SaveChangesAsync();

            TempData["Success"] = hadPassword
                ? _t["Đã đổi mật khẩu. Lần đăng nhập sau hãy dùng mật khẩu mới."].Value
                : _t["Đã đặt mật khẩu. Giờ bạn đăng nhập được bằng cả Google lẫn email + mật khẩu."].Value;
            return RedirectToAction(nameof(Profile));
        }

        // POST: /Account/Avatar — đổi ảnh đại diện (dùng chung cho khách và nhân viên)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(AvatarMaxBytes + 64 * 1024)]
        public async Task<IActionResult> Avatar(IFormFile? avatar, string? returnUrl)
        {
            var user = await CurrentUser();
            if (user == null) return Challenge();

            var (url, error) = await ImageUpload.SaveAsync(avatar, _env.WebRootPath, ImageUpload.AvatarFolder, AvatarMaxBytes);
            if (error != null)
            {
                TempData["Error"] = error;
                return BackTo(returnUrl);
            }

            ImageUpload.Delete(user.Avatar, _env.WebRootPath, ImageUpload.AvatarFolder);   // xóa ảnh cũ
            user.Avatar = url;
            await _context.SaveChangesAsync();
            await UserSignIn.SignInAsync(HttpContext, user);

            TempData["Success"] = _t["Đã đổi ảnh đại diện."].Value;
            return BackTo(returnUrl);
        }

        // POST: /Account/RemoveAvatar — quay về avatar chữ cái
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAvatar(string? returnUrl)
        {
            var user = await CurrentUser();
            if (user == null) return Challenge();

            ImageUpload.Delete(user.Avatar, _env.WebRootPath, ImageUpload.AvatarFolder);
            user.Avatar = null;
            await _context.SaveChangesAsync();
            await UserSignIn.SignInAsync(HttpContext, user);

            TempData["Success"] = _t["Đã gỡ ảnh đại diện."].Value;
            return BackTo(returnUrl);
        }

        private IActionResult BackTo(string? returnUrl) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction(nameof(Profile));

        private Task<User?> CurrentUser()
        {
            int.TryParse(User.FindFirst("UserId")?.Value, out var id);
            return _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        }

        private async Task<AccountProfileViewModel> BuildProfile(User user) => new()
        {
            Email = user.Email,
            Name = user.Fullname ?? user.Email,
            Avatar = user.Avatar,
            OrderCount = await _context.Orders.CountAsync(o => o.UserId == user.Id),
            HasPassword = Passwords.HasPassword(user),
            Info = new ProfileInfoForm { Fullname = user.Fullname ?? "" }
        };
    }
}
