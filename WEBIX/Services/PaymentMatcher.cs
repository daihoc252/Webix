using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using WEBIX.Helpers;
using WEBIX.Models;

namespace WEBIX.Services
{
    /// <summary>
    /// Khớp 1 giao dịch tiền vào với đơn hàng rồi tự xác nhận thanh toán.
    /// Dùng ở webhook ngân hàng (Controllers/Api/PaymentWebhookController.cs)
    /// và nút "Giả lập tiền vào" ở trang admin Giao dịch (chỉ môi trường Development).
    ///
    /// Quy tắc:
    ///   - Tìm mã đơn WX + 10 số trong nội dung chuyển khoản (app ngân hàng hay viết hoa / chèn chữ khác).
    ///   - Cùng giao dịch báo 2 lần (trùng ProviderTxnId) → bỏ qua, không xác nhận 2 lần.
    ///   - Đơn "Chờ thanh toán" (hoặc "Đã hủy" mà khách vẫn chuyển) + đủ tiền → xác nhận.
    ///   - Chuyển thiếu → ghi chú vào đơn để nhân viên liên hệ.
    /// </summary>
    public class PaymentMatcher
    {
        private static readonly Regex OrderCodePattern = new(@"WX\d{10}", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly WebixdbContext _db;
        private readonly OrderWorkflow _workflow;
        private readonly ILogger<PaymentMatcher> _logger;

        public PaymentMatcher(WebixdbContext db, OrderWorkflow workflow, ILogger<PaymentMatcher> logger)
        {
            _db = db;
            _workflow = workflow;
            _logger = logger;
        }

        public record Incoming(string Provider, string TxnId, decimal Amount, string? Content,
                               string? Gateway = null, string? ReferenceCode = null, DateTime? TransactionAt = null);

        /// <returns>Giao dịch đã lưu, hoặc null nếu giao dịch này đã xử lý trước đó (trùng).</returns>
        public async Task<PaymentTransaction?> ProcessAsync(Incoming tx)
        {
            if (await _db.PaymentTransactions.AnyAsync(t => t.Provider == tx.Provider && t.ProviderTxnId == tx.TxnId))
                return null;

            var record = new PaymentTransaction
            {
                Provider = tx.Provider,
                ProviderTxnId = Cut(tx.TxnId, 50)!,
                Amount = tx.Amount,
                Content = Cut(tx.Content, 500),
                Gateway = Cut(tx.Gateway, 50),
                ReferenceCode = Cut(tx.ReferenceCode, 100),
                TransactionAt = tx.TransactionAt,
                CreatedAt = DateTime.Now,
                Result = PaymentTransaction.NoOrder
            };

            var code = OrderCodePattern.Match(tx.Content ?? "").Value.ToUpperInvariant();
            var order = code.Length == 0 ? null
                : await _db.Orders.Include(o => o.OrderDetails).ThenInclude(d => d.Product)
                                  .FirstOrDefaultAsync(o => o.Code == code);

            if (order != null)
            {
                record.OrderId = order.Id;
                var vnd = tx.Amount.ToString("N0", new System.Globalization.CultureInfo("vi-VN")) + " đ";

                if (OrderStatus.IsCounted(order.Status))
                {
                    record.Result = PaymentTransaction.AlreadyPaid;
                    order.StaffNote = OrderWorkflow.AppendNote(order.StaffNote,
                        $"[{DateTime.Now:dd/MM HH:mm}] Nhận thêm {vnd} cho đơn đã thanh toán — kiểm tra hoàn tiền.");
                }
                else if (tx.Amount < order.Total)
                {
                    record.Result = PaymentTransaction.Underpaid;
                    order.StaffNote = OrderWorkflow.AppendNote(order.StaffNote,
                        $"[{DateTime.Now:dd/MM HH:mm}] Khách chuyển thiếu: nhận {vnd} / cần {order.Total.ToString("N0", new System.Globalization.CultureInfo("vi-VN"))} đ.");
                }
                else
                {
                    record.Result = PaymentTransaction.Matched;
                }
            }

            _db.PaymentTransactions.Add(record);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // 2 lần báo cùng lúc: lần kia đã lưu trước (vướng khóa UNIQUE) → coi như trùng
                _db.ChangeTracker.Clear();
                if (await _db.PaymentTransactions.AnyAsync(t => t.Provider == tx.Provider && t.ProviderTxnId == tx.TxnId))
                    return null;
                throw;
            }

            if (record.Result == PaymentTransaction.Matched && order != null)
            {
                await _workflow.ConfirmPaymentAsync(order,
                    $"[{DateTime.Now:dd/MM HH:mm}] Tự xác nhận: nhận {tx.Amount.ToString("N0", new System.Globalization.CultureInfo("vi-VN"))} đ qua {tx.Gateway ?? tx.Provider} (GD {tx.TxnId}).");
                _logger.LogInformation("Đơn {Code} đã tự xác nhận thanh toán ({Amount})", order.Code, tx.Amount);
            }
            return record;
        }

        private static string? Cut(string? s, int max) => s == null ? null : s.Length > max ? s[..max] : s;
    }
}
