namespace WEBIX.Helpers
{
    /// <summary>
    /// Chủ đề tin nhắn liên hệ (cột ContactMessages.Topic) và tên hiển thị.
    /// </summary>
    public static class ContactTopic
    {
        public const string Consult = "Consult";
        public const string Support = "Support";
        public const string Payment = "Payment";
        public const string Custom = "Custom";
        public const string Other = "Other";

        public static readonly string[] All = { Consult, Support, Payment, Custom, Other };

        public static string DisplayName(string? topic) => topic switch
        {
            Consult => "Tư vấn chọn template",
            Support => "Hỗ trợ kỹ thuật",
            Payment => "Thanh toán, hoàn tiền",
            Custom => "Làm theo yêu cầu",
            Other => "Khác",
            _ => topic ?? ""
        };

        public static string Icon(string? topic) => topic switch
        {
            Consult => "bi-compass",
            Support => "bi-tools",
            Payment => "bi-credit-card",
            Custom => "bi-brush",
            _ => "bi-chat-dots"
        };
    }
}
