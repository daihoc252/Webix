using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WEBIX.Services;
using WEBIX.ViewModel;

namespace WEBIX.Controllers.Api
{
    /// <summary>
    /// Ngân hàng báo tiền vào → tự xác nhận đơn, admin không phải bấm tay.
    ///
    /// Dùng SePay (sepay.vn, có gói miễn phí): SePay đọc biến động số dư tài khoản ngân hàng
    /// rồi gọi POST /api/payment/sepay mỗi khi có tiền vào.
    /// Cấu hình trên SePay → Tích hợp Webhooks:
    ///   URL          : https://<tên-miền-của-bạn>/api/payment/sepay
    ///   Chứng thực   : API Key — giá trị trùng với Payment__SePayApiKey trong .env
    ///   Kiểu sự kiện : Có tiền vào
    /// </summary>
    [ApiController]
    [Route("api/payment")]
    [IgnoreAntiforgeryToken]
    public class PaymentWebhookController : ControllerBase
    {
        private readonly PaymentMatcher _matcher;
        private readonly PaymentSettings _payment;
        private readonly ILogger<PaymentWebhookController> _logger;

        public PaymentWebhookController(PaymentMatcher matcher, IOptions<PaymentSettings> payment, ILogger<PaymentWebhookController> logger)
        {
            _matcher = matcher;
            _payment = payment.Value;
            _logger = logger;
        }

        // Dữ liệu SePay gửi (https://docs.sepay.vn/tich-hop-webhooks.html)
        public class SePayPayload
        {
            [JsonPropertyName("id")] public long Id { get; set; }
            [JsonPropertyName("gateway")] public string? Gateway { get; set; }
            [JsonPropertyName("transactionDate")] public string? TransactionDate { get; set; }
            [JsonPropertyName("accountNumber")] public string? AccountNumber { get; set; }
            [JsonPropertyName("code")] public string? Code { get; set; }
            [JsonPropertyName("content")] public string? Content { get; set; }
            [JsonPropertyName("transferType")] public string? TransferType { get; set; }
            [JsonPropertyName("transferAmount")] public decimal TransferAmount { get; set; }
            [JsonPropertyName("referenceCode")] public string? ReferenceCode { get; set; }
            [JsonPropertyName("description")] public string? Description { get; set; }
        }

        // POST: /api/payment/sepay
        [HttpPost("sepay")]
        public async Task<IActionResult> SePay([FromBody] SePayPayload body)
        {
            if (string.IsNullOrWhiteSpace(_payment.SePayApiKey))
            {
                _logger.LogWarning("Nhận webhook SePay nhưng chưa cấu hình Payment__SePayApiKey trong .env");
                return StatusCode(503, new { success = false, message = "Webhook chưa được cấu hình" });
            }
            if (!ValidKey(Request.Headers.Authorization.ToString(), _payment.SePayApiKey))
                return Unauthorized(new { success = false });

            // Chỉ quan tâm tiền vào; tiền ra vẫn trả success để SePay không gửi lại
            if (!string.Equals(body.TransferType, "in", StringComparison.OrdinalIgnoreCase) || body.TransferAmount <= 0)
                return Ok(new { success = true });

            DateTime? at = DateTime.TryParse(body.TransactionDate, out var d) ? d : null;
            // Có ngân hàng để mã đơn trong "code", có ngân hàng chỉ có trong "content"
            var content = string.Join(" ", new[] { body.Code, body.Content, body.Description }.Where(s => !string.IsNullOrWhiteSpace(s)));

            var tx = await _matcher.ProcessAsync(new PaymentMatcher.Incoming(
                "SePay", body.Id.ToString(), body.TransferAmount, content, body.Gateway, body.ReferenceCode, at));

            return Ok(new { success = true, result = tx?.Result ?? "Duplicate" });
        }

        // Header dạng "Apikey xxxxx"; so sánh thời gian cố định để không đoán dần được key
        private static bool ValidKey(string header, string expected)
        {
            const string prefix = "Apikey ";
            if (!header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            var given = Encoding.UTF8.GetBytes(header[prefix.Length..].Trim());
            return CryptographicOperations.FixedTimeEquals(given, Encoding.UTF8.GetBytes(expected));
        }
    }
}
