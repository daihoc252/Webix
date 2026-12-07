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
                return Content("Đơn hàng chưa hoàn tất nên chưa tải được template.", "text/plain; charset=utf-8");

            var product = order.OrderDetails.Select(d => d.Product).FirstOrDefault(p => p?.Id == productId);
            if (product == null) return NotFound();

            var path = TemplateFiles.PathOf(_env, product.DownloadFile);
            if (path != null)
                return PhysicalFile(path, "application/octet-stream", TemplateFiles.DownloadName(product.Name, product.DownloadFile!));

            // Chưa có file tải lên nhưng có link ngoài (Google Drive...)
            if (!string.IsNullOrWhiteSpace(product.DownloadUrl)) return Redirect(product.DownloadUrl);
            return Content("Template này chưa có file, nhân viên sẽ gửi riêng cho bạn.", "text/plain; charset=utf-8");
        }
    }
}
