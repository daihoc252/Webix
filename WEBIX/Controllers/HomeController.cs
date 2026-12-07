using WEBIX.Localization;
using Microsoft.Extensions.Localization;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.ViewModel;

namespace WEBIX.Controllers
{
    public class HomeController : Controller
    {
        // Bộ dịch (Resources/en.json): chữ tiếng Việt → tiếng Anh khi khách chọn English
        private IStringLocalizer _t => HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

        private readonly WebixdbContext _context;

        public HomeController(WebixdbContext context)
        {
            _context = context;
        }

        private const int PageSize = 9;

        // /?q=landing&categoryId=1&sort=price-asc&page=2
        public IActionResult Index(string? q, int? categoryId, string? sort, int page = 1)
        {
            var query = _context.Products.Include(p => p.Category).AsQueryable();

            // 1. Tìm kiếm theo tên, mô tả, công nghệ
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(p => p.Name.Contains(q)
                                      || (p.Description != null && p.Description.Contains(q))
                                      || (p.Technology != null && p.Technology.Contains(q)));
            }

            // 2. Lọc theo danh mục
            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            // 3. Sắp xếp
            sort = string.IsNullOrEmpty(sort) ? "popular" : sort;
            query = sort switch
            {
                "newest" => query.OrderByDescending(p => p.Id),
                "price-asc" => query.OrderBy(p => p.Price),
                "price-desc" => query.OrderByDescending(p => p.Price),
                "name" => query.OrderBy(p => p.Name),
                _ => query.OrderByDescending(p => p.Sold)
            };

            // 4. Phân trang
            int totalResults = query.Count();
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalResults / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var products = query.Skip((page - 1) * PageSize).Take(PageSize).ToList();

            // 5. Dữ liệu phụ: danh mục kèm số lượng, template nổi bật, thống kê
            var categories = _context.Categories
                .OrderBy(c => c.Id)
                .Select(c => new CategoryItem { Id = c.Id, Name = c.Name, Count = c.Products.Count })
                .ToList();

            var featured = _context.Products.Include(p => p.Category)
                .OrderByDescending(p => p.Sold)
                .Take(3)
                .ToList();

            var model = new HomeIndexViewModel
            {
                Products = products,
                Featured = featured,
                Categories = categories,
                Q = q,
                CategoryId = categoryId,
                Sort = sort,
                Page = page,
                TotalPages = totalPages,
                TotalResults = totalResults,
                TotalTemplates = _context.Products.Count(),
                TotalSold = _context.Products.Sum(p => (int?)p.Sold) ?? 0,
                BestSellerIds = featured.Select(p => p.Id).ToHashSet()
            };

            return View(model);
        }

        // GET: /Home/About — trang Giới thiệu (số liệu lấy thật từ database)
        public async Task<IActionResult> About()
        {
            var model = new AboutViewModel
            {
                Templates = await _context.Products.CountAsync(),
                Sold = await _context.Products.SumAsync(p => (int?)p.Sold) ?? 0,
                Categories = await _context.Categories.CountAsync(),
                Customers = await _context.Users.CountAsync(u => u.Role == AppRoles.Customer)
            };
            return View(model);
        }

        // GET: /Home/Contact — trang Liên hệ
        // ?topic=Custom để chọn sẵn chủ đề (ví dụ từ nút "Làm theo yêu cầu")
        public IActionResult Contact(string? topic)
        {
            var model = new ContactViewModel();

            if (topic != null && ContactTopic.All.Contains(topic))
                model.Topic = topic;

            // Đã đăng nhập: điền sẵn tên + email
            if (User.Identity?.IsAuthenticated == true)
            {
                model.Name = User.Identity.Name ?? "";
                model.Email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? "";
            }

            return View(model);
        }

        // POST: /Home/Contact — lưu tin nhắn vào bảng ContactMessages
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(ContactViewModel model)
        {
            if (!ContactTopic.All.Contains(model.Topic))
                ModelState.AddModelError(nameof(model.Topic), _t["Vui lòng chọn chủ đề"].Value);

            if (!ModelState.IsValid)
                return View(model);

            _context.ContactMessages.Add(new ContactMessage
            {
                Name = model.Name.Trim(),
                Email = model.Email.Trim(),
                Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
                Topic = model.Topic,
                Message = model.Message.Trim(),
                UserId = int.TryParse(User.FindFirst("UserId")?.Value, out var uid) ? uid : null
            });
            await _context.SaveChangesAsync();

            // PRG: chuyển hướng để F5 không gửi lại form
            TempData["ContactSent"] = model.Name.Trim();
            return RedirectToAction(nameof(Contact));
        }

        // GET: /Home/Terms — Điều khoản dịch vụ (link ở chân trang, trang thanh toán, trang đăng ký)
        public IActionResult Terms()
        {
            return View();
        }

        // GET: /Home/Privacy — Chính sách bảo mật
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
