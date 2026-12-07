using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.ViewModel.Admin;

namespace WEBIX.Areas.Admin.Controllers
{
    /// <summary>
    /// Danh mục template. Mọi nhân viên được xem; Admin gốc và Quản lý được thêm/sửa/xóa.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.Staff)]
    public class CategoriesController : Controller
    {
        private readonly WebixdbContext _context;

        public CategoriesController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Categories
        public async Task<IActionResult> Index()
        {
            ViewBag.Rows = await LoadRows();
            return View(new CategoryFormViewModel());
        }

        // POST: /Admin/Categories/Create  (form nằm ngay trên trang danh sách)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.ManageCategories)]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            var name = model.Name?.Trim() ?? "";
            if (await NameExists(name, null))
                ModelState.AddModelError(nameof(model.Name), "Đã có danh mục tên này");

            if (!ModelState.IsValid)
            {
                ViewBag.Rows = await LoadRows();
                return View("Index", model);
            }

            _context.Categories.Add(new Category { Name = name });
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã thêm danh mục \"{name}\".";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Categories/Edit/5
        [Authorize(Policy = AppPolicies.ManageCategories)]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            return View(new CategoryFormViewModel { Id = category.Id, Name = category.Name });
        }

        // POST: /Admin/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.ManageCategories)]
        public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            model.Id = id;
            var name = model.Name?.Trim() ?? "";
            if (await NameExists(name, id))
                ModelState.AddModelError(nameof(model.Name), "Đã có danh mục tên này");

            if (!ModelState.IsValid) return View(model);

            category.Name = name;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã đổi tên danh mục thành \"{name}\".";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Categories/Delete/5  — trang xác nhận
        [Authorize(Policy = AppPolicies.ManageCategories)]
        public async Task<IActionResult> Delete(int id)
        {
            var row = (await LoadRows()).FirstOrDefault(r => r.Id == id);
            if (row == null) return NotFound();

            return View(row);
        }

        // POST: /Admin/Categories/Delete/5
        // Sản phẩm thuộc danh mục này không bị xóa, chỉ chuyển về "Chưa phân loại".
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.ManageCategories)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();

            int moved = category.Products.Count;
            foreach (var p in category.Products) p.CategoryId = null;

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = moved > 0
                ? $"Đã xóa danh mục \"{category.Name}\". {moved} template chuyển về Chưa phân loại."
                : $"Đã xóa danh mục \"{category.Name}\".";
            return RedirectToAction(nameof(Index));
        }

        private Task<List<CategoryRow>> LoadRows() =>
            _context.Categories
                .OrderBy(c => c.Name)
                .Select(c => new CategoryRow
                {
                    Id = c.Id,
                    Name = c.Name,
                    Products = c.Products.Count,
                    Sold = c.Products.Sum(p => (int?)p.Sold) ?? 0
                })
                .ToListAsync();

        private Task<bool> NameExists(string name, int? exceptId) =>
            _context.Categories.AnyAsync(c => c.Name == name && c.Id != exceptId);
    }
}
