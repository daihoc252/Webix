using WEBIX.Localization;
using Microsoft.Extensions.Localization;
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
    /// Thanh toán: điền thông tin → tạo đơn "Chờ thanh toán" → hướng dẫn chuyển khoản / MoMo.
    /// Nhân viên xác nhận tiền ở /Admin/Orders, đơn "Hoàn tất" thì khách thấy link tải ở /Order.
    /// Bắt buộc đăng nhập (chưa đăng nhập → về trang Đăng nhập rồi quay lại đây).
    /// </summary>
    [Authorize]
    public class CheckoutController : Controller
    {
        // Bộ dịch (Resources/en.json): chữ tiếng Việt → tiếng Anh khi khách chọn English
        private IStringLocalizer _t => HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

        public static readonly string[] PaymentMethods = { "BankTransfer", "Momo" };

        private readonly WebixdbContext _context;
        private readonly PaymentSettings _payment;
        private readonly OrderWorkflow _workflow;

        public CheckoutController(WebixdbContext context, IOptions<PaymentSettings> payment, OrderWorkflow workflow)
        {
            _context = context;
            _payment = payment.Value;
            _workflow = workflow;
        }

        // GET: /Checkout
        public async Task<IActionResult> Index()
        {
            var lines = await CartController.LoadLinesAsync(_context, HttpContext);
            if (lines.Count == 0) return RedirectToAction("Index", "Cart");

            // Điền sẵn tên + email của tài khoản
            var user = await CurrentUser();
            return View(new CheckoutViewModel
            {
                Lines = lines,
                CustomerName = user?.Fullname ?? "",
                CustomerEmail = user?.Email ?? ""
            });
        }

        // POST: /Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            // Giá luôn tính lại từ database, không tin dữ liệu gửi lên
            var lines = await CartController.LoadLinesAsync(_context, HttpContext);
            if (lines.Count == 0) return RedirectToAction("Index", "Cart");
            model.Lines = lines;

            if (!model.AcceptTerms)
                ModelState.AddModelError(nameof(model.AcceptTerms), _t["Bạn cần đồng ý với điều khoản giấy phép"].Value);

            if (!PaymentMethods.Contains(model.PaymentMethod))
                ModelState.AddModelError(nameof(model.PaymentMethod), _t["Phương thức thanh toán không hợp lệ"].Value);

            var user = await CurrentUser();
            if (user == null) return Challenge();

            if (!ModelState.IsValid) return View(model);

            var order = new Order
            {
                Code = await NewOrderCode(),
                UserId = user.Id,
                CustomerName = model.CustomerName.Trim(),
                CustomerEmail = model.CustomerEmail.Trim(),
                Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
                Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim(),
                PaymentMethod = model.PaymentMethod,
                Status = OrderStatus.Pending,
                Total = lines.Sum(l => l.Price),
                CreatedAt = DateTime.Now
            };
            foreach (var l in lines)
            {
                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = l.ProductId,
                    ProductName = l.Name,
                    License = l.License,
                    Price = l.Price,
                    Quantity = 1
                });
            }

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            CartCookie.Write(Response, Array.Empty<CartCookie.Item>());   // làm trống giỏ
            _workflow.OrderPlaced(order);                                 // mail hướng dẫn thanh toán + QR
            return RedirectToAction(nameof(Success), new { id = order.Code });
        }

        // GET: /Checkout/Success/WX2612061234 — đặt hàng xong: hướng dẫn thanh toán
        public async Task<IActionResult> Success(string id)
        {
            var order = await OrderController.FindOwnOrder(_context, User, id);
            if (order == null) return NotFound();

            return View(new CustomerOrderViewModel { Order = order, Payment = _payment });
        }

        private Task<User?> CurrentUser()
        {
            int.TryParse(User.FindFirst("UserId")?.Value, out var id);
            return _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        }

        /// <summary>Mã đơn dạng WX + ngày (yyMMdd) + 4 số ngẫu nhiên, ví dụ WX2612061234.</summary>
        private async Task<string> NewOrderCode()
        {
            while (true)
            {
                var code = "WX" + DateTime.Now.ToString("yyMMdd") + Random.Shared.Next(1000, 10000);
                if (!await _context.Orders.AnyAsync(o => o.Code == code)) return code;
            }
        }
    }
}
