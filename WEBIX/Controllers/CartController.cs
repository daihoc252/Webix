using WEBIX.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.ViewModel;

namespace WEBIX.Controllers
{
    /// <summary>
    /// Giỏ hàng (lưu ở cookie, xem Helpers/CartCookie.cs). Khách chưa đăng nhập cũng dùng được,
    /// chỉ khi thanh toán mới cần đăng nhập (CheckoutController).
    /// </summary>
    public class CartController : Controller
    {
        // Bộ dịch (Resources/en.json): chữ tiếng Việt → tiếng Anh khi khách chọn English
        private IStringLocalizer _t => HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

        private readonly WebixdbContext _context;

        public CartController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Cart
        public async Task<IActionResult> Index()
        {
            var lines = await LoadLinesAsync(_context, HttpContext);
            return View(new CartViewModel { Lines = lines });
        }

        // POST: /Cart/Add  (form ở trang chi tiết và thẻ template)
        // buyNow = true → thêm rồi sang thẳng trang thanh toán
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int id, string? license, bool buyNow = false)
        {
            var product = await _context.Products.AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new { p.Id, p.Name, p.Price })
                .FirstOrDefaultAsync();

            if (product == null)
                return IsAjax() ? NotFound(new { error = _t["Template không tồn tại."].Value }) : NotFound();

            // Sản phẩm miễn phí không đi qua giỏ hàng: tải thẳng ở /Download/Free/{id}
            if (product.Price <= 0)
                return IsAjax()
                    ? BadRequest(new { error = _t["Sản phẩm miễn phí, bấm “Tải miễn phí” để tải về."].Value })
                    : RedirectToAction("Detail", "Product", new { id });

            var items = CartCookie.Read(Request);
            bool existed = items.Any(i => i.ProductId == id);
            items.RemoveAll(i => i.ProductId == id);                     // đã có → đổi giấy phép
            items.Add(new CartCookie.Item(id, License.Normalize(license)));
            CartCookie.Write(Response, items);

            if (buyNow) return RedirectToAction("Index", "Checkout");

            // Gọi bằng fetch (js/site.js): trả JSON để hiện thông báo, không tải lại trang
            if (IsAjax())
                return Json(new { count = items.Count, name = product.Name, existed });

            TempData["CartMessage"] = existed
                ? _t["“{0}” đã có trong giỏ, đã cập nhật giấy phép.", product.Name].Value
                : _t["Đã thêm “{0}” vào giỏ hàng.", product.Name].Value;
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/UpdateLicense — đổi giấy phép một dòng trong giỏ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateLicense(int id, string? license)
        {
            var items = CartCookie.Read(Request);
            int index = items.FindIndex(i => i.ProductId == id);
            if (index >= 0)
            {
                items[index] = items[index] with { License = License.Normalize(license) };
                CartCookie.Write(Response, items);
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int id)
        {
            var items = CartCookie.Read(Request);
            if (items.RemoveAll(i => i.ProductId == id) > 0)
                CartCookie.Write(Response, items);
            return RedirectToAction(nameof(Index));
        }

        private bool IsAjax() => Request.Headers["X-Requested-With"] == "fetch";

        /// <summary>
        /// Đọc giỏ trong cookie → các dòng có tên, ảnh, giá lấy từ database.
        /// Template đã bị xóa thì bỏ khỏi giỏ. Dùng chung cho trang Giỏ hàng và Thanh toán.
        /// </summary>
        public static async Task<List<CartLine>> LoadLinesAsync(WebixdbContext db, HttpContext http)
        {
            var items = CartCookie.Read(http.Request);
            if (items.Count == 0) return new List<CartLine>();

            var ids = items.Select(i => i.ProductId).ToList();
            var products = await db.Products.AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .Select(p => new { p.Id, p.Name, p.Image, p.Price, p.Technology, Category = p.Category != null ? p.Category.Name : null })
                .ToDictionaryAsync(p => p.Id);

            // Template khách đã mua (đơn đã thanh toán / hoàn tất) → nhắc để khỏi mua trùng
            var owned = new HashSet<int>();
            if (int.TryParse(http.User.FindFirst("UserId")?.Value, out var userId))
            {
                owned = (await db.OrderDetails
                    .Where(d => d.Order.UserId == userId && OrderStatus.Counted.Contains(d.Order.Status)
                                && d.ProductId != null && ids.Contains(d.ProductId.Value))
                    .Select(d => d.ProductId!.Value)
                    .ToListAsync()).ToHashSet();
            }

            var lines = items
                .Where(i => products.ContainsKey(i.ProductId))
                .Select(i =>
                {
                    var p = products[i.ProductId];
                    return new CartLine
                    {
                        ProductId = p.Id,
                        Name = p.Name,
                        Image = p.Image,
                        Category = p.Category,
                        Technology = p.Technology,
                        BasePrice = p.Price,
                        License = i.License,
                        Price = License.Price(p.Price, i.License),
                        AlreadyOwned = owned.Contains(p.Id)
                    };
                })
                .ToList();

            // Có template đã bị xóa → ghi lại cookie cho sạch
            if (lines.Count != items.Count)
                CartCookie.Write(http.Response, lines.Select(l => new CartCookie.Item(l.ProductId, l.License)));

            return lines;
        }
    }
}
