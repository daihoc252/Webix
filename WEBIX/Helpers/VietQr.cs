namespace WEBIX.Helpers
{
    /// <summary>
    /// Ảnh mã QR chuyển khoản chuẩn VietQR (Napas): quét bằng app ngân hàng bất kỳ là tự điền
    /// số tài khoản, số tiền và nội dung (mã đơn) → khách không gõ sai nội dung, hệ thống tự khớp được đơn.
    /// Ảnh do img.vietqr.io tạo (miễn phí), dùng được cả trên web lẫn trong mail.
    /// </summary>
    public static class VietQr
    {
        /// <param name="bankCode">Mã ngân hàng theo VietQR, ví dụ VCB, MB, TCB, ACB, ICB (VietinBank), BIDV...</param>
        public static string? ImageUrl(string? bankCode, string? accountNumber, string? accountHolder, decimal amount, string content)
        {
            if (string.IsNullOrWhiteSpace(bankCode) || string.IsNullOrWhiteSpace(accountNumber)) return null;

            return $"https://img.vietqr.io/image/{Uri.EscapeDataString(bankCode.Trim())}-{Uri.EscapeDataString(accountNumber.Trim())}-compact2.png" +
                   $"?amount={amount:0}" +
                   $"&addInfo={Uri.EscapeDataString(content)}" +
                   $"&accountName={Uri.EscapeDataString(accountHolder ?? "")}";
        }
    }
}
