using WEBIX.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.Services;

namespace WEBIX.Controllers
{
    /// <summary>
    /// Khách tải file template: GET /Download/{mã đơn}/{mã sản phẩm}?t={chữ ký}
    /// Link nằm trong mail "Link tải template" và trang chi tiết đơn (Services/DownloadLinks.cs).
    /// Điều kiện: chữ ký đúng + đơn đang "Hoàn tất" + sản phẩm có trong đơn.
    /// </summary>
    public class DownloadController : Controller
    {
        // Bộ dịch (Resources/en.json): chữ tiếng Việt → tiếng Anh khi khách chọn English
        private IStringLocalizer _t => HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

        private readonly WebixdbContext _context;
        private readonly DownloadLinks _links;
        private readonly IWebHostEnvironment _env;

        public DownloadController(WebixdbContext context, DownloadLinks links, IWebHostEnvironment env)
        {
            _context = context;
            _links = links;
            _env = env;
        }

        [HttpGet("/Download/{code}/{productId:int}")]
        public async Task<IActionResult> Get(string code, int productId, string? t)
        {
            var order = await _context.Orders.AsNoTracking()
                .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(o => o.Code == code);

            if (order == null || !_links.Verify(order.Id, productId, t)) return NotFound();
            if (order.Status != OrderStatus.Completed)
                return Content(_t["Đơn hàng chưa hoàn tất nên chưa tải được template."].Value, "text/plain; charset=utf-8");

            var product = order.OrderDetails.Select(d => d.Product).FirstOrDefault(p => p?.Id == productId);
            if (product == null) return NotFound();

            var path = TemplateFiles.PathOf(_env, product.DownloadFile);
            if (path != null)
                return PhysicalFile(path, "application/octet-stream", TemplateFiles.DownloadName(product.Name, product.DownloadFile!));

            // Chưa có file tải lên nhưng có link ngoài (Google Drive...)
            if (!string.IsNullOrWhiteSpace(product.DownloadUrl)) return Redirect(product.DownloadUrl);
            return Content(_t["Template này chưa có file, nhân viên sẽ gửi riêng cho bạn."].Value, "text/plain; charset=utf-8");
        }

        /// <summary>
        /// Sản phẩm miễn phí (giá 0đ): GET /Download/Free/{id} tải thẳng, không cần đặt hàng hay đăng nhập.
        /// Mỗi lần tải cộng 1 vào Products.Sold (hiện thành "lượt tải").
        /// </summary>
        [HttpGet("/Download/Free/{id:int}")]
        public async Task<IActionResult> Free(int id)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null || !ProductKind.IsFree(product)) return NotFound();

            var path = TemplateFiles.PathOf(_env, product.DownloadFile);
            if (path == null && string.IsNullOrWhiteSpace(product.DownloadUrl))
                return Content(_t["Sản phẩm này chưa có file tải về."].Value, "text/plain; charset=utf-8");

            product.Sold++;
            await _context.SaveChangesAsync();

            return path != null
                ? PhysicalFile(path, "application/octet-stream", TemplateFiles.DownloadName(product.Name, product.DownloadFile!))
                : Redirect(product.DownloadUrl!);
        }
    }
}
