using Microsoft.EntityFrameworkCore;
using WEBIX.Models;

namespace WEBIX.Services
{
    /// <summary>
    /// Danh sách yêu thích ♥.
    ///   Đã đăng nhập : lưu trong bảng Wishlists (xem được trên mọi máy).
    ///   Chưa đăng nhập: lưu tạm trong cookie "wx-wish" (dạng "5,7,12"); đăng nhập xong gộp vào bảng
    ///                   (AccountController.FinishSignIn → MergeGuestAsync).
    /// </summary>
    public class WishlistStore
    {
        public const string CookieName = "wx-wish";
        public const int MaxItems = 100;

        private readonly WebixdbContext _db;
        private readonly IHttpContextAccessor _http;
        private List<int>? _cache;   // đọc 1 lần mỗi request (layout + trang dùng chung)

        public WishlistStore(WebixdbContext db, IHttpContextAccessor http)
        {
            _db = db;
            _http = http;
        }

        private HttpContext Http => _http.HttpContext!;

        private int? UserId =>
            int.TryParse(Http.User.FindFirst("UserId")?.Value, out var id) ? id : null;

        /// <summary>Mã các template đã yêu thích, mới thêm trước.</summary>
        public async Task<List<int>> IdsAsync()
        {
            if (_cache != null) return _cache;

            var userId = UserId;
            _cache = userId == null
                ? ReadCookie(Http.Request)
                : await _db.Wishlists.Where(w => w.UserId == userId)
                    .OrderByDescending(w => w.CreatedAt)
                    .Select(w => w.ProductId)
                    .ToListAsync();
            return _cache;
        }

        /// <summary>Bật/tắt ♥ một template. Trả về true nếu sau khi bấm template đang được yêu thích.</summary>
        public async Task<bool> ToggleAsync(int productId)
        {
            var ids = await IdsAsync();
            bool on = !ids.Contains(productId);
            await SetAsync(productId, on);
            return on;
        }

        public async Task SetAsync(int productId, bool on)
        {
            var ids = await IdsAsync();
            if (ids.Contains(productId) == on) return;

            var userId = UserId;
            if (userId != null)
            {
                if (on)
                    _db.Wishlists.Add(new Wishlist { UserId = userId.Value, ProductId = productId, CreatedAt = DateTime.Now });
                else
                    await _db.Wishlists.Where(w => w.UserId == userId && w.ProductId == productId).ExecuteDeleteAsync();

                try { await _db.SaveChangesAsync(); }
                catch (DbUpdateException) { _db.ChangeTracker.Clear(); }   // bấm 2 tab cùng lúc → dòng đã có, bỏ qua
            }

            if (on) ids.Insert(0, productId); else ids.Remove(productId);
            if (userId == null) WriteCookie(Http.Response, ids);
        }

        /// <summary>Sau khi đăng nhập: chuyển các template trong cookie vào tài khoản rồi xóa cookie.</summary>
        public async Task MergeGuestAsync(int userId)
        {
            var guest = ReadCookie(Http.Request);
            if (guest.Count == 0) return;

            var have = await _db.Wishlists.Where(w => w.UserId == userId).Select(w => w.ProductId).ToListAsync();
            var valid = await _db.Products.Where(p => guest.Contains(p.Id)).Select(p => p.Id).ToListAsync();
            var now = DateTime.Now;

            // cookie lưu mới trước → thêm từ cũ đến mới để thứ tự giữ nguyên
            foreach (var id in guest.AsEnumerable().Reverse().Where(id => valid.Contains(id) && !have.Contains(id)))
            {
                _db.Wishlists.Add(new Wishlist { UserId = userId, ProductId = id, CreatedAt = now });
                now = now.AddMilliseconds(1);
            }

            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException) { _db.ChangeTracker.Clear(); }

            Http.Response.Cookies.Delete(CookieName);
            _cache = null;
        }

        public static List<int> ReadCookie(HttpRequest request)
        {
            var raw = request.Cookies[CookieName];
            var ids = new List<int>();
            if (string.IsNullOrEmpty(raw)) return ids;

            foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries).Take(MaxItems))
                if (int.TryParse(part, out var id) && id > 0 && !ids.Contains(id))
                    ids.Add(id);
            return ids;
        }

        private static void WriteCookie(HttpResponse response, List<int> ids)
        {
            if (ids.Count == 0)
            {
                response.Cookies.Delete(CookieName);
                return;
            }

            response.Cookies.Append(CookieName, string.Join(",", ids.Take(MaxItems)), new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddDays(90),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });
        }
    }
}
