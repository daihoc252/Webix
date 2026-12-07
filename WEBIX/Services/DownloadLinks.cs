using System.Security.Cryptography;
using System.Text;
using WEBIX.Models;

namespace WEBIX.Services
{
    /// <summary>
    /// Link tải template cho từng đơn: /Download/{mã đơn}/{mã sản phẩm}?t={chữ ký}
    /// Chữ ký HMAC gắn với đúng đơn + sản phẩm → không đoán được link của đơn khác,
    /// gửi được qua mail (khách bấm là tải, không cần đăng nhập).
    /// Đơn bị đổi khỏi "Hoàn tất" (hủy, hoàn tiền) thì link tự hết tác dụng.
    ///
    /// Khóa bí mật: App__DownloadSecret trong .env; không có thì dùng Mail__ReplySecret / chuỗi kết nối DB.
    /// </summary>
    public class DownloadLinks
    {
        private readonly byte[] _key;

        public DownloadLinks(IConfiguration config)
        {
            var secret = new[] { config["App:DownloadSecret"], config["Mail:ReplySecret"], config.GetConnectionString("DefaultConnection") }
                .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)) ?? "webix-local-dev";
            _key = SHA256.HashData(Encoding.UTF8.GetBytes("download|" + secret));
        }

        public string Token(int orderId, int productId)
        {
            var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes($"{orderId}:{productId}"));
            return Convert.ToHexString(hash)[..24].ToLowerInvariant();
        }

        public bool Verify(int orderId, int productId, string? token) =>
            token != null && CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(Token(orderId, productId)), Encoding.ASCII.GetBytes(token.ToLowerInvariant()));

        /// <summary>
        /// Link tải theo mã sản phẩm cho đơn (sản phẩm phải được nạp sẵn trong OrderDetails).
        /// Có file tải lên → link có chữ ký; chỉ có DownloadUrl → link ngoài (Drive...).
        /// </summary>
        public Dictionary<int, string> For(Order order, string baseUrl)
        {
            var result = new Dictionary<int, string>();
            foreach (var d in order.OrderDetails)
            {
                var p = d.Product;
                if (p == null || result.ContainsKey(p.Id) || !p.HasDownload) continue;
                result[p.Id] = !string.IsNullOrWhiteSpace(p.DownloadFile)
                    ? $"{baseUrl}/Download/{order.Code}/{p.Id}?t={Token(order.Id, p.Id)}"
                    : p.DownloadUrl!;
            }
            return result;
        }
    }
}
