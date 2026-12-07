using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.ViewModel.Admin;

namespace WEBIX.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.Staff)]   // mọi nhân viên (Admin gốc, Quản lý, Dev, Tư vấn) mới vào được
    public class DashboardController : Controller
    {
        private readonly WebixdbContext _context;

        public DashboardController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Admin  hoặc  /Admin/Dashboard
        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel
            {
                TotalProducts = await _context.Products.CountAsync(),
                TotalSold = await _context.Products.SumAsync(p => (int?)p.Sold) ?? 0,
                TotalUsers = await _context.Users.CountAsync(),
                TotalAdmins = await _context.Users.CountAsync(u => u.Role != AppRoles.Customer),
                TotalCategories = await _context.Categories.CountAsync(),

                Revenue = await _context.Orders
                    .Where(o => OrderStatus.Counted.Contains(o.Status))
                    .SumAsync(o => (decimal?)o.Total) ?? 0,
                PaidOrders = await _context.Orders.CountAsync(o => OrderStatus.Counted.Contains(o.Status)),
                PendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
                WaitingDelivery = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Paid),
                RecentOrders = await _context.Orders
                    .Include(o => o.OrderDetails)
                    .OrderByDescending(o => o.CreatedAt)
                    .Take(5)
                    .ToListAsync(),

                TopProducts = await _context.Products
                    .Include(p => p.Category)
                    .OrderByDescending(p => p.Sold)
                    .Take(5)
                    .ToListAsync(),

                CategoryStats = await _context.Categories
                    .Select(c => new CategoryStat
                    {
                        Name = c.Name,
                        Products = c.Products.Count,
                        Sold = c.Products.Sum(p => (int?)p.Sold) ?? 0
                    })
                    .OrderByDescending(c => c.Sold)
                    .ToListAsync(),

                NewestUsers = await _context.Users
                    .OrderByDescending(u => u.Id)
                    .Take(5)
                    .ToListAsync()
            };

            return View(model);
        }
    }
}
