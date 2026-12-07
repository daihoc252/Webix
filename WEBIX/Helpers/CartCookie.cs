namespace WEBIX.Helpers
{
    /// <summary>
    /// Giỏ hàng lưu trong cookie "wx-cart" để khách chưa đăng nhập cũng thêm được.
    /// Định dạng: "5:personal,7:commercial" (mã sản phẩm : giấy phép).
    /// Template là sản phẩm số nên mỗi template chỉ có 1 dòng, không có số lượng.
    /// Cookie chỉ lưu mã sản phẩm; giá luôn lấy lại từ database khi hiển thị và khi đặt hàng.
    /// </summary>
    public static class CartCookie
    {
        public const string Name = "wx-cart";
        private const int MaxItems = 30;

        public record Item(int ProductId, string License);

        public static List<Item> Read(HttpRequest request)
        {
            var raw = request.Cookies[Name];
            var items = new List<Item>();
            if (string.IsNullOrEmpty(raw)) return items;

            foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries).Take(MaxItems))
            {
                var bits = part.Split(':');
                if (int.TryParse(bits[0], out var id) && id > 0 && items.All(i => i.ProductId != id))
                    items.Add(new Item(id, License.Normalize(bits.Length > 1 ? bits[1] : null)));
            }
            return items;
        }

        public static void Write(HttpResponse response, IEnumerable<Item> items)
        {
            var value = string.Join(",", items.Take(MaxItems).Select(i => $"{i.ProductId}:{i.License}"));
            if (value.Length == 0)
            {
                response.Cookies.Delete(Name);
                return;
            }

            response.Cookies.Append(Name, value, new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddDays(30),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });
        }

        /// <summary>Số món trong giỏ (hiện trên icon giỏ hàng ở menu).</summary>
        public static int Count(HttpRequest request) => Read(request).Count;
    }
}
