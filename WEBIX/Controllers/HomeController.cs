using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;

namespace WEBIX.Controllers
{
    public class HomeController : Controller
    {
        private readonly WebixdbContext _context;

        public HomeController(WebixdbContext context)
        {
            _context = context;
        }

        // /?q=landing&categoryId=1
        public IActionResult Index(string? q, int? categoryId)
        {
            var query = _context.Products.Include(p => p.Category).AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(p => p.Name.Contains(q)
                                      || (p.Description != null && p.Description.Contains(q))
                                      || (p.Technology != null && p.Technology.Contains(q)));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            ViewBag.Categories = _context.Categories.OrderBy(c => c.Id).ToList();
            ViewBag.Q = q;
            ViewBag.CategoryId = categoryId;

            return View(query.OrderByDescending(p => p.Sold).ToList());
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
