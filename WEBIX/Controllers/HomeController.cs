using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;
using WEBIX.ViewModel;

namespace WEBIX.Controllers
{
    public class HomeController : Controller
    {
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
