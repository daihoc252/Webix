using WEBIX.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;
using WEBIX.Services;

namespace WEBIX.Controllers
{
    /// <summary>
    /// Trang Yêu thích (/Wishlist) + nút ♥ trên card / trang chi tiết (js/components/template-card.js).
    /// Ai cũng dùng được: khách chưa đăng nhập lưu bằng cookie, đã đăng nhập lưu trong database (WishlistStore).
    /// </summary>
    public class WishlistController : Controller
    {
        // Bộ dịch (Resources/en.json): chữ tiếng Việt → tiếng Anh khi khách chọn English
        private IStringLocalizer _t => HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

        private readonly WebixdbContext _context;
        private readonly WishlistStore _wishlist;

        public WishlistController(WebixdbContext context, WishlistStore wishlist)
        {
            _context = context;
            _wishlist = wishlist;
        }

        // GET: /Wishlist
        public async Task<IActionResult> Index()
        {
            var ids = await _wishlist.IdsAsync();
            var products = await _context.Products.Include(p => p.Category)
                .Where(p => ids.Contains(p.Id))
                .ToListAsync();

            // Giữ thứ tự: template mới bấm ♥ đứng trước
            return View(products.OrderBy(p => ids.IndexOf(p.Id)).ToList());
        }

        // POST: /Wishlist/Toggle — bấm ♥ (gọi bằng fetch). Trả về trạng thái mới + tổng số để cập nhật icon trên menu.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            if (!await _context.Products.AnyAsync(p => p.Id == id))
                return NotFound(new { error = _t["Template không tồn tại."].Value });

            var on = await _wishlist.ToggleAsync(id);
            return Json(new { on, count = (await _wishlist.IdsAsync()).Count });
        }

        // POST: /Wishlist/Remove — nút "Bỏ yêu thích" trên trang này khi trình duyệt tắt JavaScript
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            await _wishlist.SetAsync(id, false);
            return RedirectToAction(nameof(Index));
        }

        // POST: /Wishlist/Import — chuyển danh sách cũ lưu trong localStorage (bản trước) lên server, chạy 1 lần
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Import([FromForm] int[] ids)
        {
            ids = ids.Distinct().Take(WishlistStore.MaxItems).ToArray();
            var valid = await _context.Products
                .Where(p => ids.Contains(p.Id))
                .Select(p => p.Id).ToListAsync();

            foreach (var id in ids.Where(valid.Contains).Reverse())
                await _wishlist.SetAsync(id, true);

            return Json(new { count = (await _wishlist.IdsAsync()).Count });
        }
    }
}
