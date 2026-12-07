namespace WEBIX.Helpers
{
    /// <summary>
    /// Trạng thái đơn hàng (cột Orders.Status) và tên hiển thị.
    /// Template là sản phẩm số nên không có bước giao hàng:
    /// Chờ thanh toán → Đã thanh toán → Hoàn tất (đã gửi link tải), hoặc Đã hủy.
    /// </summary>
    public static class OrderStatus
    {
        public const string Pending = "Pending";
        public const string Paid = "Paid";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Pending, Paid, Completed, Cancelled };

        /// <summary>Các trạng thái tính vào doanh thu và lượt bán.</summary>
        public static readonly string[] Counted = { Paid, Completed };

        public static bool IsCounted(string? status) => status != null && Counted.Contains(status);

        public static string DisplayName(string? status) => status switch
        {
            Pending => "Chờ thanh toán",
            Paid => "Đã thanh toán",
            Completed => "Hoàn tất",
            Cancelled => "Đã hủy",
            _ => status ?? ""
        };

        /// <summary>Class CSS cho badge trạng thái (admin.css: .wx-order-*)</summary>
        public static string CssClass(string? status) => "wx-order-" + (status ?? "").ToLower();

        public static string PaymentName(string? method) => method switch
        {
            "BankTransfer" => "Chuyển khoản",
            "Momo" => "Ví MoMo",
            _ => method ?? ""
        };
    }
}
