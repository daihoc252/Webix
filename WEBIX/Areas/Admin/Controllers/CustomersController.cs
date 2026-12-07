using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.ViewModel.Admin;

namespace WEBIX.Areas.Admin.Controllers
{
    /// <summary>
    /// Khách hàng (tài khoản Role = Customer).
    ///   Xem             : Admin gốc, Quản lý, Tư vấn bán hàng
    ///   Khóa, đổi mật khẩu: Admin gốc, Quản lý
    ///   Cấp quyền nhân viên: chỉ Admin gốc
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.ViewCustomers)]
    public class CustomersController : Controller
    {
        private readonly WebixdbContext _context;

        public CustomersController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Customers
        public async Task<IActionResult> Index()
        {
            var rows = await _context.Users
                .Where(u => u.Role == AppRoles.Customer)
                .Select(u => new CustomerRow
                {
                    Id = u.Id,
                    Name = u.Fullname ?? u.Email,
                    Email = u.Email,
                    Avatar = u.Avatar,
                    IsActive = u.IsActive,
                    Orders = _context.Orders.Count(o => o.UserId == u.Id),
                    Spent = _context.Orders
                        .Where(o => o.UserId == u.Id && OrderStatus.Counted.Contains(o.Status))
                        .Sum(o => (decimal?)o.Total) ?? 0,
                    LastOrderAt = _context.Orders
                        .Where(o => o.UserId == u.Id)
                        .Max(o => (DateTime?)o.CreatedAt)
                })
                .OrderByDescending(r => r.Spent)
                .ThenBy(r => r.Name)
                .ToListAsync();

            return View(rows);
        }

        // GET: /Admin/Customers/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var model = await BuildDetail(id);
            if (model == null) return NotFound();
            return View(model);
        }

        // POST: /Admin/Customers/ToggleActive/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.ManageCustomers)]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var user = await FindCustomer(id);
            if (user == null) return NotFound();

            user.IsActive = !user.IsActive;
            await _context.SaveChangesAsync();

            TempData["Success"] = user.IsActive
                ? $"Đã mở khóa tài khoản \"{user.Fullname}\"."
                : $"Đã khóa tài khoản \"{user.Fullname}\".";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /Admin/Customers/ResetPassword/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.ManageCustomers)]
        public async Task<IActionResult> ResetPassword(int id, [Bind(Prefix = "ResetPassword")] ResetPasswordViewModel form)
        {
            var user = await FindCustomer(id);
            if (user == null) return NotFound();

            if (!ModelState.IsValid)
            {
                var model = (await BuildDetail(id))!;
                model.ResetPassword = form;
                return View(nameof(Details), model);
            }

            user.Password = Passwords.Hash(form.NewPassword);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã đặt lại mật khẩu cho \"{user.Fullname}\". Hãy báo mật khẩu mới cho khách.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /Admin/Customers/Promote/5  — Admin gốc cấp quyền nhân viên cho tài khoản khách
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.ManageStaff)]
        public async Task<IActionResult> Promote(int id, string role)
        {
            var user = await FindCustomer(id);
            if (user == null) return NotFound();

            if (!AppRoles.AssignableStaff.Contains(role))
            {
                TempData["Error"] = "Vai trò không hợp lệ.";
                return RedirectToAction(nameof(Details), new { id });
            }

            user.Role = role;
            user.IsAdmin = true;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cấp quyền {AppRoles.DisplayName(role)} cho \"{user.Fullname}\".";
            return RedirectToAction("Index", "Staff");
        }

        private Task<User?> FindCustomer(int id) =>
            _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == AppRoles.Customer);

        private async Task<CustomerDetailViewModel?> BuildDetail(int id)
        {
            var user = await FindCustomer(id);
            if (user == null) return null;

            var orders = await _context.Orders
                .Include(o => o.OrderDetails)
                .Where(o => o.UserId == id)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return new CustomerDetailViewModel
            {
                Customer = user,
                Orders = orders,
                Spent = orders.Where(o => OrderStatus.IsCounted(o.Status)).Sum(o => o.Total)
            };
        }
    }
}
