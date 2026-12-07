using WEBIX.Localization;
using Microsoft.Extensions.Localization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.Services;
using WEBIX.ViewModel;

namespace WEBIX.Controllers
{
    /// <summary>
    /// "Đơn hàng của tôi": khách xem đơn, hướng dẫn thanh toán, link tải khi đơn hoàn tất, hủy đơn chưa thanh toán.
    /// </summary>
    [Authorize]
    public class OrderController : Controller
    {
        // Bộ dịch (Resources/en.json): chữ tiếng Việt → tiếng Anh khi khách chọn English
        private IStringLocalizer _t => HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

        private readonly WebixdbContext _context;
        private readonly PaymentSettings _payment;

        public OrderController(WebixdbContext context, IOptions<PaymentSettings> payment)
        {
            _context = context;
            _payment = payment.Value;
        }

        // GET: /Order
        public async Task<IActionResult> Index()
        {
            int userId = CurrentUserId(User);
            var orders = await _context.Orders.AsNoTracking()
                .Include(o => o.OrderDetails)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(orders);
        }

        // GET: /Order/Detail/WX2612061234
        public async Task<IActionResult> Detail(string id, [FromServices] DownloadLinks links)
        {
            var order = await FindOwnOrder(_context, User, id);
            if (order == null) return NotFound();

            var model = new CustomerOrderViewModel { Order = order, Payment = _payment };

            // Chỉ đơn "Hoàn tất" mới lộ link tải (file tải lên → link có chữ ký, xem Services/DownloadLinks.cs)
            if (order.Status == OrderStatus.Completed)
            {
                var ids = order.OrderDetails.Where(d => d.ProductId != null).Select(d => d.ProductId!.Value).ToList();
                var products = await _context.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
                foreach (var d in order.OrderDetails)
                    if (d.ProductId != null && products.TryGetValue(d.ProductId.Value, out var p)) d.Product = p;
                model.Downloads = links.For(order, "");
            }

            return View(model);
        }

        // GET: /Order/Status/WX2612061234 — trang thanh toán hỏi mỗi vài giây xem tiền đã vào chưa
        public async Task<IActionResult> Status(string id)
        {
            int userId = CurrentUserId(User);
            var status = await _context.Orders.Where(o => o.Code == id && o.UserId == userId)
                .Select(o => o.Status).FirstOrDefaultAsync();
            if (status == null) return NotFound();
            return Json(new { status, name = OrderStatus.DisplayName(status) });
        }

        // POST: /Order/Cancel/WX2612061234 — chỉ hủy được đơn chưa thanh toán
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(string id)
        {
            int userId = CurrentUserId(User);
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Code == id && o.UserId == userId);
            if (order == null) return NotFound();

            if (order.Status == OrderStatus.Pending)
            {
                order.Status = OrderStatus.Cancelled;
                await _context.SaveChangesAsync();      // trang chi tiết tự hiện "Đơn hàng đã bị hủy"
            }
            else
            {
                TempData["OrderError"] = _t["Đơn đã thanh toán nên không tự hủy được, hãy nhắn Admin để được hỗ trợ."].Value;
            }

            return RedirectToAction(nameof(Detail), new { id });
        }

        private static int CurrentUserId(ClaimsPrincipal user) =>
            int.TryParse(user.FindFirst("UserId")?.Value, out var id) ? id : 0;

        /// <summary>Đơn của chính người đang đăng nhập (người khác đoán mã đơn cũng không xem được).</summary>
        public static Task<Order?> FindOwnOrder(WebixdbContext db, ClaimsPrincipal user, string? code)
        {
            int userId = CurrentUserId(user);
            return db.Orders.AsNoTracking()
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Code == code && o.UserId == userId);
        }
    }
}
