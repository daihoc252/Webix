using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.Services;

namespace WEBIX.Areas.Admin.Controllers
{
    /// <summary>
    /// Đơn hàng: Admin gốc, Quản lý, Tư vấn bán hàng được xem và cập nhật trạng thái.
    /// Đơn chỉ được tạo từ trang Thanh toán của khách, admin không tạo/xóa đơn.
    /// Chuyển khoản ngân hàng được tự xác nhận qua webhook (Controllers/Api/PaymentWebhookController.cs), danh sách ở trang Giao dịch.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.ManageOrders)]
    public class OrdersController : Controller
    {
        private readonly WebixdbContext _context;
        private readonly OrderWorkflow _workflow;

        public OrdersController(WebixdbContext context, OrderWorkflow workflow)
        {
            _context = context;
            _workflow = workflow;
        }

        // GET: /Admin/Orders
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderDetails)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(orders);
        }

        // GET: /Admin/Orders/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
                .Include(o => o.User)
                .Include(o => o.HandledBy)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            return View(order);
        }

        // POST: /Admin/Orders/UpdateStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? staffNote)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();

            if (!OrderStatus.All.Contains(status))
            {
                TempData["Error"] = "Trạng thái không hợp lệ.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Cập nhật lượt bán + gửi mail cho khách (Services/OrderWorkflow.cs)
            var oldStatus = order.Status;
            int? staffId = int.TryParse(User.FindFirst("UserId")?.Value, out var sid) ? sid : null;
            await _workflow.ChangeStatusAsync(order, status, staffId, staffNote);

            TempData["Success"] = oldStatus == status
                ? $"Đã lưu ghi chú đơn {order.Code}."
                : $"Đơn {order.Code}: {OrderStatus.DisplayName(oldStatus)} → {OrderStatus.DisplayName(status)}.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
