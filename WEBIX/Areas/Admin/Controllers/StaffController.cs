using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.ViewModel.Admin;

namespace WEBIX.Areas.Admin.Controllers
{
    /// <summary>
    /// Quản lý tài khoản nhân viên: chỉ Admin gốc (SuperAdmin) được dùng.
    /// Admin gốc tạo tài khoản, chọn vai trò (Quản lý / Dev / Tư vấn bán hàng),
    /// đổi mật khẩu, khóa hoặc mở khóa. Tài khoản Admin gốc không sửa/khóa được ở đây.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.ManageStaff)]
    public class StaffController : Controller
    {
        private readonly WebixdbContext _context;

        public StaffController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Staff
        public async Task<IActionResult> Index()
        {
            var staff = await _context.Users
                .Where(u => u.Role != AppRoles.Customer)
                .OrderBy(u => u.Role == AppRoles.SuperAdmin ? 0 : 1)
                .ThenBy(u => u.Role)
                .ThenBy(u => u.Fullname)
                .ToListAsync();

            return View(staff);
        }

        // GET: /Admin/Staff/Create
        public IActionResult Create()
        {
            return View("Form", new StaffFormViewModel { Role = AppRoles.Sales });
        }

        // POST: /Admin/Staff/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StaffFormViewModel model)
        {
            model.Id = null;
            var email = model.Email.Trim();

            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), "Vui lòng nhập mật khẩu");

            if (!AppRoles.AssignableStaff.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), "Vai trò không hợp lệ");

            if (await _context.Users.AnyAsync(u => u.Email == email))
                ModelState.AddModelError(nameof(model.Email), "Email này đã có tài khoản");

            if (!ModelState.IsValid)
                return View("Form", model);

            var user = new User
            {
                Fullname = model.Fullname.Trim(),
                Email = email,
                Password = Passwords.Hash(model.Password!),
                Role = model.Role,
                IsAdmin = true,          // giữ cột cũ: nhân viên = true
                IsActive = model.IsActive
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã tạo tài khoản {AppRoles.DisplayName(user.Role)} cho \"{user.Fullname}\".";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Staff/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var user = await FindEditableStaff(id);
            if (user == null) return NotFound();

            return View("Form", new StaffFormViewModel
            {
                Id = user.Id,
                Fullname = user.Fullname ?? "",
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive
            });
        }

        // POST: /Admin/Staff/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, StaffFormViewModel model)
        {
            var user = await FindEditableStaff(id);
            if (user == null) return NotFound();

            model.Id = id;
            var email = model.Email.Trim();

            if (!AppRoles.AssignableStaff.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), "Vai trò không hợp lệ");

            if (await _context.Users.AnyAsync(u => u.Email == email && u.Id != id))
                ModelState.AddModelError(nameof(model.Email), "Email này đã có tài khoản khác dùng");

            if (!ModelState.IsValid)
                return View("Form", model);

            user.Fullname = model.Fullname.Trim();
            user.Email = email;
            user.Role = model.Role;
            user.IsActive = model.IsActive;

            // Để trống mật khẩu = giữ mật khẩu cũ
            if (!string.IsNullOrWhiteSpace(model.Password))
                user.Password = Passwords.Hash(model.Password);

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật tài khoản \"{user.Fullname}\".";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Staff/ToggleActive/5  — khóa / mở khóa nhanh
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var user = await FindEditableStaff(id);
            if (user == null) return NotFound();

            user.IsActive = !user.IsActive;
            await _context.SaveChangesAsync();

            TempData["Success"] = user.IsActive
                ? $"Đã mở khóa tài khoản \"{user.Fullname}\"."
                : $"Đã khóa tài khoản \"{user.Fullname}\". Nhân viên này bị đăng xuất ngay.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Staff/Demote/5  — thu hồi quyền, chuyển về tài khoản khách hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Demote(int id)
        {
            var user = await FindEditableStaff(id);
            if (user == null) return NotFound();

            user.Role = AppRoles.Customer;
            user.IsAdmin = false;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã thu hồi quyền nhân viên của \"{user.Fullname}\" (chuyển thành khách hàng).";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Chỉ lấy tài khoản nhân viên được phép sửa: không phải khách hàng, không phải Admin gốc.
        /// </summary>
        private Task<User?> FindEditableStaff(int id) =>
            _context.Users.FirstOrDefaultAsync(u =>
                u.Id == id &&
                u.Role != AppRoles.Customer &&
                u.Role != AppRoles.SuperAdmin);
    }
}
