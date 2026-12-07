using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;

namespace WEBIX.Controllers
{
    /// <summary>
    /// API phụ cho ô chat (js/components/chat-widget.js và js/admin/admin-chat.js):
    ///   POST /Chat/Upload   : tải ảnh lên trước, rồi gửi đường dẫn ảnh qua SignalR
    ///   GET  /Chat/Suggest  : "Trợ lý" tìm template theo từ khóa khách gõ
    /// </summary>
    public class ChatController : Controller
    {
        private const long MaxBytes = 3 * 1024 * 1024;   // 3 MB

        private readonly WebixdbContext _db;
        private readonly IWebHostEnvironment _env;

        public ChatController(WebixdbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]          // gọi bằng fetch từ ô chat, không có form
        [RequestSizeLimit(MaxBytes + 64 * 1024)]
        public async Task<IActionResult> Upload(IFormFile? file)
        {
            var (url, error) = await ImageUpload.SaveAsync(file, _env.WebRootPath, ImageUpload.ChatFolder, MaxBytes);
            return error != null ? BadRequest(new { error }) : Json(new { url });
        }

        /// <summary>Gợi ý tối đa 3 template khớp từ khóa (tên, công nghệ, danh mục).</summary>
        [HttpGet]
        public async Task<IActionResult> Suggest(string? q)
        {
            q = q?.Trim().ToLowerInvariant() ?? "";
            var words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 2).Take(5).ToList();

            // Số template ít nên lấy hết rồi lọc trong bộ nhớ, chấm điểm theo số từ khớp
            var products = await _db.Products.AsNoTracking()
                .Select(p => new { p.Id, p.Name, p.Price, p.Image, p.Sold, p.Technology, Category = p.Category != null ? p.Category.Name : null })
                .ToListAsync();

            var items = products
                .Select(p =>
                {
                    var text = $"{p.Name} {p.Technology} {p.Category}".ToLowerInvariant();
                    return new { p, score = words.Count(w => text.Contains(w)) };
                })
                .Where(x => words.Count == 0 || x.score > 0)
                .OrderByDescending(x => x.score).ThenByDescending(x => x.p.Sold)
                .Take(3)
                .Select(x => new { x.p.Id, x.p.Name, x.p.Price, x.p.Image, Url = "/Product/Detail/" + x.p.Id });

            return Json(items);
        }

        /// <summary>Đường dẫn ảnh hợp lệ: chỉ nhận ảnh đã tải lên qua Upload.</summary>
        public static bool IsValidImageUrl(string? url, string webRoot) =>
            ImageUpload.IsInFolder(url, webRoot, ImageUpload.ChatFolder);
    }
}
