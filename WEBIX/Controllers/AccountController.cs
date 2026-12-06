using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.ViewModel;

namespace WEBIX.Controllers
{
    public class AccountController : Controller
    {
        private readonly WebixdbContext _context;

        public AccountController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Account/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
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

            var user = _context.Users.FirstOrDefault(u => u.Email == model.Email.Trim());

            if (user == null)
            {
                ModelState.AddModelError("Email", "Tài khoản không tồn tại");
                return View(model);
            }

            if (user.Password != model.Password.Trim())
            {
                ModelState.AddModelError("Password", "Mật khẩu không đúng");
                return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError("Email", "Tài khoản này đã bị khóa. Vui lòng liên hệ quản trị viên.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Fullname ?? user.Email),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("UserId", user.Id.ToString()),
                // Vai trò dùng cho phân quyền: [Authorize(Policy = ...)] / User.IsInRole(...)
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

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
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();

            if (_context.Users.Any(u => u.Email == email))
            {
                ModelState.AddModelError("Email", "Email này đã được đăng ký");
                return View(model);
            }

            var user = new User
            {
                Fullname = model.Fullname.Trim(),
                Email = email,
                Password = model.Password.Trim(),
                IsAdmin = false,
                Role = AppRoles.Customer,
                IsActive = true
            };

            _context.Users.Add(user);
            _context.SaveChanges();

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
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
    }
}
