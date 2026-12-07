using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.Security;
using WEBIX.Services;

namespace WEBIX.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.Staff)]   // mọi nhân viên (Admin gốc, Quản lý, Dev, Tư vấn) mới vào được
    public class ProductsController : Controller
    {
        private readonly WebixdbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly OrderWorkflow _workflow;

        // File template tối đa 200 MB (Helpers/TemplateFiles.cs) + phần còn lại của form
        private const long UploadLimit = TemplateFiles.MaxBytes + 1024 * 1024;

        public ProductsController(WebixdbContext context, IWebHostEnvironment env, OrderWorkflow workflow)
        {
            _context = context;
            _env = env;
            _workflow = workflow;
        }

        /// <summary>
        /// Lưu file template (nếu có chọn). Trả về false + lỗi vào ModelState nếu file không hợp lệ.
        /// File cũ chỉ bị xóa sau khi lưu database thành công (xem chỗ gọi).
        /// </summary>
        private async Task<bool> ApplyTemplateFileAsync(Product product, IFormFile? templateFile, bool removeFile)
        {
            if (templateFile != null && templateFile.Length > 0)
            {
                var (stored, error) = await TemplateFiles.SaveAsync(templateFile, _env);
                if (error != null)
                {
                    ModelState.AddModelError("templateFile", error);
                    return false;
                }
                product.DownloadFile = stored;
            }
            else if (removeFile)
            {
                product.DownloadFile = null;
            }
            return true;
        }

        /// <summary>Template vừa có file/link → hoàn tất các đơn "Đã thanh toán" đang chờ file.</summary>
        private async Task<string> CompleteWaitingOrdersAsync(Product product)
        {
            if (!product.HasDownload) return "";
            int? staffId = int.TryParse(User.FindFirst("UserId")?.Value, out var sid) ? sid : null;
            int done = await _workflow.CompleteReadyOrdersAsync(product.Id, staffId);
            return done > 0 ? $" {done} đơn đang chờ file đã tự hoàn tất và gửi link tải cho khách." : "";
        }

        // GET: Admin/Products
        public async Task<IActionResult> Index()
        {
            var products = _context.Products.Include(p => p.Category).OrderByDescending(p => p.Id);
            ViewBag.Categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();
            return View(await products.ToListAsync());
        }

        // GET: Admin/Products/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: Admin/Products/Create
        [Authorize(Policy = AppPolicies.EditProducts)]
        public IActionResult Create()
        {
            ViewData["CategoryId"] = new SelectList(_context.Categories.OrderBy(c => c.Name), "Id", "Name");
            return View();
        }

        // POST: Admin/Products/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.EditProducts)]
        [RequestSizeLimit(UploadLimit)]
        [RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Create([Bind("Id,Name,Price,Image,Description,DemoUrl,DownloadUrl,Technology,Sold,CategoryId")] Product product, IFormFile? templateFile)
        {
            if (ModelState.IsValid && await ApplyTemplateFileAsync(product, templateFile, false))
            {
                _context.Add(product);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã thêm template \"{product.Name}\".";
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories.OrderBy(c => c.Name), "Id", "Name", product.CategoryId);
            return View(product);
        }

        // GET: Admin/Products/Edit/5
        [Authorize(Policy = AppPolicies.EditProducts)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories.OrderBy(c => c.Name), "Id", "Name", product.CategoryId);
            return View(product);
        }

        // POST: Admin/Products/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.EditProducts)]
        [RequestSizeLimit(UploadLimit)]
        [RequestFormLimits(MultipartBodyLengthLimit = UploadLimit)]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Price,Image,Description,DemoUrl,DownloadUrl,Technology,Sold,CategoryId")] Product product, IFormFile? templateFile, bool removeFile = false)
        {
            if (id != product.Id)
            {
                return NotFound();
            }

            // File hiện tại không nằm trong form → lấy từ database để không bị mất khi lưu
            var oldFile = await _context.Products.Where(p => p.Id == id).Select(p => p.DownloadFile).FirstOrDefaultAsync();
            product.DownloadFile = oldFile;

            if (ModelState.IsValid && await ApplyTemplateFileAsync(product, templateFile, removeFile))
            {
                try
                {
                    _context.Update(product);
                    await _context.SaveChangesAsync();
                    if (oldFile != product.DownloadFile) TemplateFiles.Delete(_env, oldFile);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                TempData["Success"] = $"Đã cập nhật template \"{product.Name}\"." + await CompleteWaitingOrdersAsync(product);
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories.OrderBy(c => c.Name), "Id", "Name", product.CategoryId);
            return View(product);
        }

        // GET: Admin/Products/Delete/5
        [Authorize(Policy = AppPolicies.DeleteProducts)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: Admin/Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.DeleteProducts)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                TempData["Success"] = $"Đã xóa template \"{product.Name}\".";
            }

            await _context.SaveChangesAsync();
            TemplateFiles.Delete(_env, product?.DownloadFile);   // đơn cũ không còn trỏ tới template này nữa
            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}
