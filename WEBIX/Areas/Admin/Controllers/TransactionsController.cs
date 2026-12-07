using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.Services;
using WEBIX.ViewModel;

namespace WEBIX.Areas.Admin.Controllers
{
    /// <summary>
    /// Giao dịch chuyển khoản ngân hàng báo về (webhook SePay → Controllers/Api/PaymentWebhookController.cs).
    /// Đơn khớp + đủ tiền được hệ thống tự xác nhận; trang này để nhân viên theo dõi
    /// các giao dịch chuyển thiếu / sai nội dung cần xử lý tay.
    /// Môi trường Development có thêm nút "Giả lập tiền vào" để thử mà không cần chuyển tiền thật.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.ManageOrders)]
    public class TransactionsController : Controller
    {
        private readonly WebixdbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly PaymentSettings _payment;

        public TransactionsController(WebixdbContext context, IWebHostEnvironment env, IOptions<PaymentSettings> payment)
        {
            _context = context;
            _env = env;
            _payment = payment.Value;
        }

        // GET: /Admin/Transactions
        public async Task<IActionResult> Index()
        {
            var list = await _context.PaymentTransactions
                .Include(t => t.Order)
                .OrderByDescending(t => t.CreatedAt)
                .Take(300)
                .ToListAsync();

            ViewBag.WebhookUrl = $"{Request.Scheme}://{Request.Host}/api/payment/sepay";
            ViewBag.WebhookReady = !string.IsNullOrWhiteSpace(_payment.SePayApiKey);
            ViewBag.CanSimulate = _env.IsDevelopment();
            ViewBag.PendingCodes = await _context.Orders
                .Where(o => o.Status == Helpers.OrderStatus.Pending && o.PaymentMethod == "BankTransfer")
                .OrderByDescending(o => o.CreatedAt).Take(20)
                .Select(o => new { o.Code, o.Total }).ToListAsync();
            return View(list);
        }

        // POST: /Admin/Transactions/Simulate — chỉ chạy ở Development, giả lập ngân hàng báo tiền vào
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Simulate(string content, decimal amount, [FromServices] PaymentMatcher matcher)
        {
            if (!_env.IsDevelopment()) return NotFound();
            if (amount <= 0 || string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Nhập nội dung chuyển khoản và số tiền.";
                return RedirectToAction(nameof(Index));
            }

            var tx = await matcher.ProcessAsync(new PaymentMatcher.Incoming(
                "Test", "TEST-" + Guid.NewGuid().ToString("N")[..12], amount, content.Trim(), "Giả lập", null, DateTime.Now));

            TempData["Success"] = tx?.Result switch
            {
                PaymentTransaction.Matched => "Đã giả lập tiền vào: đơn được tự xác nhận và mail đã gửi cho khách.",
                PaymentTransaction.Underpaid => "Đã giả lập: chuyển thiếu tiền, đơn được ghi chú để nhân viên xử lý.",
                PaymentTransaction.AlreadyPaid => "Đã giả lập: đơn này đã thanh toán từ trước.",
                _ => "Đã giả lập: không tìm thấy mã đơn trong nội dung chuyển khoản."
            };
            return RedirectToAction(nameof(Index));
        }
    }
}
