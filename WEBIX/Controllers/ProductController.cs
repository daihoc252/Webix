using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;
using WEBIX.ViewModel;

namespace WEBIX.Controllers
{
    public class ProductController : Controller
    {
        private readonly WebixdbContext _context;

        public ProductController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Product/Detail/5
        public IActionResult Detail(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = _context.Products
                .Include(p => p.Category)
                .FirstOrDefault(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            // Template tương tự: ưu tiên cùng danh mục, thiếu thì lấy thêm template bán chạy
            var related = _context.Products
                .Include(p => p.Category)
                .Where(p => p.Id != product.Id && p.CategoryId == product.CategoryId)
                .OrderByDescending(p => p.Sold)
                .Take(3)
                .ToList();

            if (related.Count < 3)
            {
                var excludeIds = related.Select(p => p.Id).Append(product.Id).ToList();
                related.AddRange(_context.Products
                    .Include(p => p.Category)
                    .Where(p => !excludeIds.Contains(p.Id))
                    .OrderByDescending(p => p.Sold)
                    .Take(3 - related.Count)
                    .ToList());
            }

            var bestSellerIds = _context.Products
                .OrderByDescending(p => p.Sold)
                .Take(3)
                .Select(p => p.Id)
                .ToList();

            var model = new ProductDetailViewModel
            {
                Product = product,
                Related = related,
                IsBestSeller = bestSellerIds.Contains(product.Id),
                Technologies = (product.Technology ?? "")
                    .Split(new[] { '+', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList()
            };

            ViewBag.BestSellerIds = bestSellerIds;

            return View(model);
        }
    }
}
