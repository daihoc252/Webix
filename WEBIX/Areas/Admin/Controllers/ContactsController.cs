using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;
using WEBIX.Security;

namespace WEBIX.Areas.Admin.Controllers
{
    /// <summary>
    /// Tin nhắn khách gửi từ trang Liên hệ.
    ///   Xem, đánh dấu đã xử lý: Admin gốc, Quản lý, Tư vấn bán hàng
    ///   Xóa                   : Admin gốc, Quản lý
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.ManageOrders)]
    public class ContactsController : Controller
    {
        private readonly WebixdbContext _context;

        public ContactsController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Contacts
        public async Task<IActionResult> Index()
        {
            var messages = await _context.ContactMessages
                .Include(m => m.HandledBy)
                .OrderBy(m => m.IsHandled)              // chưa xử lý lên trước
                .ThenByDescending(m => m.CreatedAt)
                .ToListAsync();

            return View(messages);
        }

        // GET: /Admin/Contacts/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var message = await _context.ContactMessages
                .Include(m => m.HandledBy)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (message == null) return NotFound();

            // Người gửi có tài khoản → hiện link tới trang khách hàng
            ViewBag.CustomerId = message.UserId.HasValue
                && await _context.Users.AnyAsync(u => u.Id == message.UserId && u.Role == AppRoles.Customer)
                ? message.UserId
                : null;

            return View(message);
        }

        // POST: /Admin/Contacts/ToggleHandled/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleHandled(int id)
        {
            var message = await _context.ContactMessages.FindAsync(id);
            if (message == null) return NotFound();

            message.IsHandled = !message.IsHandled;
            message.HandledById = message.IsHandled && int.TryParse(User.FindFirst("UserId")?.Value, out var staffId)
                ? staffId
                : null;
            await _context.SaveChangesAsync();

            TempData["Success"] = message.IsHandled
                ? $"Đã đánh dấu tin của \"{message.Name}\" là đã xử lý."
                : $"Đã chuyển tin của \"{message.Name}\" về chưa xử lý.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Contacts/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AppPolicies.ManageCustomers)]
        public async Task<IActionResult> Delete(int id)
        {
            var message = await _context.ContactMessages.FindAsync(id);
            if (message == null) return NotFound();

            _context.ContactMessages.Remove(message);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã xóa tin nhắn của \"{message.Name}\".";
            return RedirectToAction(nameof(Index));
        }
    }
}
