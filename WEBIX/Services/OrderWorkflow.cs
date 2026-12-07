using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.Services.Mail;
using WEBIX.ViewModel;

namespace WEBIX.Services
{
    /// <summary>
    /// Xử lý trạng thái đơn hàng ở 1 chỗ, dùng chung cho:
    ///   - Thanh toán (CheckoutController)          : đặt hàng → mail hướng dẫn thanh toán + QR
    ///   - Webhook ngân hàng (PaymentWebhookController): tiền vào → tự xác nhận
    ///   - Trang admin (Admin/OrdersController)      : nhân viên đổi trạng thái bằng tay
    /// Mỗi lần đổi trạng thái: cập nhật lượt bán + gửi mail cho khách.
    /// </summary>
    public class OrderWorkflow
    {
        private readonly WebixdbContext _db;
        private readonly EmailQueue _mail;
        private readonly PaymentSettings _payment;
        private readonly AppSettings _app;
        private readonly IHttpContextAccessor _http;
        private readonly DownloadLinks _links;

        public OrderWorkflow(WebixdbContext db, EmailQueue mail, IOptions<PaymentSettings> payment,
                             IOptions<AppSettings> app, IHttpContextAccessor http, DownloadLinks links)
        {
            _links = links;
            _db = db;
            _mail = mail;
            _payment = payment.Value;
            _app = app.Value;
            _http = http;
        }

        /// <summary>Địa chỉ website để tạo link trong mail: App__BaseUrl trong .env, không có thì lấy từ request hiện tại.</summary>
        public string BaseUrl()
        {
            if (!string.IsNullOrWhiteSpace(_app.BaseUrl)) return _app.BaseUrl.TrimEnd('/');
            var req = _http.HttpContext?.Request;
            return req == null ? "" : $"{req.Scheme}://{req.Host}";
        }

        /// <summary>Đơn vừa tạo: gửi mail hướng dẫn thanh toán kèm mã QR.</summary>
        public void OrderPlaced(Order order) =>
            _mail.Enqueue(EmailTemplates.OrderPlaced(order, _payment, BaseUrl()));

        /// <summary>Đơn kèm chi tiết + sản phẩm (cần cho lượt bán và link tải).</summary>
        public Task<Order?> LoadAsync(int orderId) =>
            _db.Orders.Include(o => o.OrderDetails).ThenInclude(d => d.Product)
                      .FirstOrDefaultAsync(o => o.Id == orderId);

        /// <summary>
        /// Đổi trạng thái đơn (đơn phải được nạp bằng LoadAsync).
        /// Sang "Đã thanh toán" / "Hoàn tất" thì gửi mail cho khách.
        /// </summary>
        public async Task ChangeStatusAsync(Order order, string status, int? staffId = null, string? staffNote = null, bool keepNote = false)
        {
            var oldStatus = order.Status;

            // Lượt bán: chưa tính → đã thanh toán/hoàn tất thì cộng, ngược lại thì trừ
            bool wasCounted = OrderStatus.IsCounted(oldStatus);
            bool nowCounted = OrderStatus.IsCounted(status);
            if (wasCounted != nowCounted)
            {
                int sign = nowCounted ? 1 : -1;
                foreach (var d in order.OrderDetails.Where(d => d.Product != null))
                    d.Product!.Sold = Math.Max(0, d.Product.Sold + sign * d.Quantity);
            }

            order.Status = status;
            if (!keepNote) order.StaffNote = string.IsNullOrWhiteSpace(staffNote) ? null : staffNote.Trim();
            if (staffId != null) order.HandledById = staffId;
            await _db.SaveChangesAsync();

            if (oldStatus == status) return;
            if (status == OrderStatus.Completed)
                _mail.Enqueue(EmailTemplates.OrderCompleted(order, _links.For(order, BaseUrl()), BaseUrl()));
            else if (status == OrderStatus.Paid)
                _mail.Enqueue(EmailTemplates.OrderPaid(order, BaseUrl()));
        }

        /// <summary>
        /// Tiền đã vào (webhook ngân hàng): mọi template trong đơn đều có file/link tải → "Hoàn tất" luôn
        /// (mail link tải cho khách), thiếu → "Đã thanh toán", khi admin tải file lên sẽ tự hoàn tất.
        /// </summary>
        public Task ConfirmPaymentAsync(Order order, string note)
        {
            bool allHaveLinks = AllHaveDownloads(order);
            order.StaffNote = AppendNote(order.StaffNote, note);
            return ChangeStatusAsync(order, allHaveLinks ? OrderStatus.Completed : OrderStatus.Paid, keepNote: true);
        }

        public static bool AllHaveDownloads(Order order) =>
            order.OrderDetails.Count > 0 && order.OrderDetails.All(d => d.Product?.HasDownload == true);

        /// <summary>
        /// Admin vừa thêm file/link cho template: các đơn "Đã thanh toán" có template này
        /// mà nay đủ file → tự chuyển "Hoàn tất" và gửi mail link tải. Trả về số đơn đã hoàn tất.
        /// </summary>
        public async Task<int> CompleteReadyOrdersAsync(int productId, int? staffId)
        {
            var orders = await _db.Orders
                .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
                .Where(o => o.Status == OrderStatus.Paid && o.OrderDetails.Any(d => d.ProductId == productId))
                .ToListAsync();

            int done = 0;
            foreach (var o in orders.Where(AllHaveDownloads))
            {
                o.StaffNote = AppendNote(o.StaffNote, $"[{DateTime.Now:dd/MM HH:mm}] Tự hoàn tất: template đã có file tải.");
                await ChangeStatusAsync(o, OrderStatus.Completed, staffId, keepNote: true);
                done++;
            }
            return done;
        }

        public static string AppendNote(string? existing, string note)
        {
            var text = string.IsNullOrWhiteSpace(existing) ? note : existing + "\n" + note;
            return text.Length > 500 ? text[^500..] : text;
        }
    }
}
