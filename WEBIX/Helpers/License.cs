namespace WEBIX.Helpers
{
    /// <summary>
    /// Giấy phép khi mua template. Giá tính từ giá gốc của sản phẩm (Products.Price).
    /// Dùng chung cho trang chi tiết, giỏ hàng, thanh toán và đơn hàng.
    /// </summary>
    public static class License
    {
        public const string Personal = "personal";       // dùng cho 1 website của mình
        public const string Commercial = "commercial";   // dùng cho website của khách hàng

        public const int CommercialMultiplier = 3;       // giá thương mại = 3 lần giá cá nhân

        public static bool IsValid(string? license) => license == Personal || license == Commercial;

        public static string Normalize(string? license) => license == Commercial ? Commercial : Personal;

        public static decimal Price(decimal basePrice, string? license) =>
            license == Commercial ? basePrice * CommercialMultiplier : basePrice;

        public static string DisplayName(string? license) => license == Commercial ? "Thương mại" : "Cá nhân";

        public static string Description(string? license) => license == Commercial
            ? "Dùng cho website của khách hàng"
            : "Dùng cho 1 website của bạn";
    }
}
