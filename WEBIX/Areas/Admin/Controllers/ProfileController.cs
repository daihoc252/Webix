using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.ViewModel.Admin;

namespace WEBIX.Areas.Admin.Controllers
{
    /// <summary>
    /// "Tài khoản của tôi": mọi nhân viên tự đổi họ tên và mật khẩu.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.Staff)]
    public class ProfileController : Controller
    {
        private readonly WebixdbContext _context;

        public ProfileController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Profile
        public async Task<IActionResult> Index()
        {
            var user = await CurrentUser();
            if (user == null) return Challenge();

            return View(BuildModel(user));
        }

        // POST: /Admin/Profile/UpdateInfo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInfo([Bind(Prefix = "Info")] ProfileInfoForm form)
        {
            var user = await CurrentUser();
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
            {
                var model = BuildModel(user);
                model.Info = form;
                return View(nameof(Index), model);
            }

            user.Fullname = form.Fullname.Trim();
            await _context.SaveChangesAsync();

            // Cập nhật lại cookie đăng nhập để tên mới hiện ngay trên sidebar
            await UserSignIn.SignInAsync(HttpContext, user);

            TempData["Success"] = "Đã cập nhật họ tên.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Profile/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordForm form)
        {
            var user = await CurrentUser();
            if (user == null) return Challenge();

            if (ModelState.IsValid && Passwords.Verify(user, form.CurrentPassword) != Passwords.Result.Ok)
                ModelState.AddModelError("Password.CurrentPassword", "Mật khẩu hiện tại không đúng");

            if (!ModelState.IsValid)
                return View(nameof(Index), BuildModel(user));

            user.Password = Passwords.Hash(form.NewPassword);   // lưu dạng băm (Security/Passwords.cs)
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã đổi mật khẩu. Lần đăng nhập sau hãy dùng mật khẩu mới.";
            return RedirectToAction(nameof(Index));
        }

        private Task<User?> CurrentUser()
        {
            int.TryParse(User.FindFirst("UserId")?.Value, out var id);
            return _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        }

        private static ProfileViewModel BuildModel(User user) => new()
        {
            Email = user.Email,
            Role = user.Role,
            Avatar = user.Avatar,
            Info = new ProfileInfoForm { Fullname = user.Fullname ?? "" }
        };
    }
}
