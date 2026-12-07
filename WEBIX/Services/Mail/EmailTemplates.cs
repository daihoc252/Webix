using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using WEBIX.Helpers;
using WEBIX.Models;
using WEBIX.ViewModel;

namespace WEBIX.Services.Mail
{
    /// <summary>
    /// Nội dung các mail gửi khách (HTML, CSS viết thẳng vào thẻ vì trình đọc mail không đọc file .css).
    /// Mọi dữ liệu khách nhập đều qua E() để chống chèn mã HTML.
    /// </summary>
    public static class EmailTemplates
    {
        private static readonly CultureInfo Vi = new("vi-VN");
        private static string E(string? s) => HtmlEncoder.Default.Encode(s ?? "");
        private static string Money(decimal v) => v.ToString("N0", Vi) + " đ";

        // ---------- Khung chung ----------
        private static string Layout(string heading, string body, string baseUrl, string? footerNote = null) => $"""
            <!DOCTYPE html>
            <html lang="vi"><head><meta charset="utf-8" /><meta name="viewport" content="width=device-width" /></head>
            <body style="margin:0;padding:0;background:#f4f4f4;font-family:'Segoe UI',Arial,sans-serif;color:#111;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f4f4f4;padding:24px 12px;">
                <tr><td align="center">
                  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#fff;border:1px solid #e5e5e5;border-radius:8px;">
                    <tr><td style="padding:20px 28px;background:#111;border-radius:8px 8px 0 0;">
                      <a href="{E(baseUrl)}" style="color:#fff;font-size:20px;font-weight:800;text-decoration:none;letter-spacing:-.5px;">WEBIX.</a>
                    </td></tr>
                    <tr><td style="padding:28px;">
                      <h1 style="margin:0 0 16px;font-size:20px;line-height:1.3;">{E(heading)}</h1>
                      {body}
                    </td></tr>
                    <tr><td style="padding:16px 28px;border-top:1px solid #eee;color:#888;font-size:12px;line-height:1.6;">
                      {footerNote ?? "Mail tự động từ WEBIX. Cần hỗ trợ, hãy nhắn ô chat trên website."}
                    </td></tr>
                  </table>
                </td></tr>
              </table>
            </body></html>
            """;

        private static string Button(string text, string url) =>
            $"""<a href="{E(url)}" style="display:inline-block;padding:12px 22px;background:#111;color:#fff;border-radius:4px;font-size:14px;font-weight:600;text-decoration:none;">{E(text)}</a>""";

        private static string P(string html) => $"""<p style="margin:0 0 14px;font-size:14px;line-height:1.6;">{html}</p>""";

        private static string Items(Order o)
        {
            var sb = new StringBuilder("""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:8px 0 18px;border-collapse:collapse;font-size:14px;">""");
            foreach (var d in o.OrderDetails)
            {
                sb.Append($"""
                    <tr><td style="padding:10px 0;border-bottom:1px solid #eee;">{E(d.ProductName)}<br /><span style="color:#888;font-size:12px;">Giấy phép {E(License.DisplayName(d.License).ToLower())}</span></td>
                    <td align="right" style="padding:10px 0;border-bottom:1px solid #eee;white-space:nowrap;">{Money(d.Price)}</td></tr>
                    """);
            }
            sb.Append($"""<tr><td style="padding:12px 0;font-weight:700;">Tổng cộng</td><td align="right" style="padding:12px 0;font-weight:700;font-size:16px;">{Money(o.Total)}</td></tr></table>""");
            return sb.ToString();
        }

        // ---------- 1. Đặt hàng: hướng dẫn thanh toán + QR ----------
        public static EmailMessage OrderPlaced(Order o, PaymentSettings pay, string baseUrl)
        {
            var url = $"{baseUrl}/Order/Detail/{o.Code}";
            var sb = new StringBuilder();
            sb.Append(P($"Chào {E(o.CustomerName)}, cảm ơn bạn đã đặt hàng tại WEBIX. Mã đơn của bạn là <b>{E(o.Code)}</b>."));
            sb.Append(Items(o));

            if (o.PaymentMethod == "Momo")
            {
                sb.Append(P($"Chuyển <b>{Money(o.Total)}</b> qua MoMo tới số <b>{E(pay.MomoPhone)}</b> ({E(pay.MomoName)}), nội dung <b>{E(o.Code)}</b>. Nhân viên xác nhận xong bạn sẽ nhận được mail kèm link tải."));
            }
            else
            {
                var qr = VietQr.ImageUrl(pay.BankCode, pay.AccountNumber, pay.AccountHolder, o.Total, o.Code);
                if (qr != null)
                    sb.Append($"""<p style="margin:0 0 8px;text-align:center;"><img src="{E(qr)}" alt="Mã QR chuyển khoản" width="240" style="max-width:100%;border:1px solid #eee;border-radius:8px;" /></p><p style="margin:0 0 16px;text-align:center;color:#888;font-size:12px;">Mở app ngân hàng → Quét QR → số tiền và nội dung đã điền sẵn</p>""");
                sb.Append($"""
                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 18px;background:#f7f7f7;border-radius:6px;font-size:14px;">
                      <tr><td style="padding:10px 14px;color:#666;">Ngân hàng</td><td align="right" style="padding:10px 14px;font-weight:600;">{E(pay.BankName)}</td></tr>
                      <tr><td style="padding:10px 14px;color:#666;">Số tài khoản</td><td align="right" style="padding:10px 14px;font-weight:600;">{E(pay.AccountNumber)}</td></tr>
                      <tr><td style="padding:10px 14px;color:#666;">Chủ tài khoản</td><td align="right" style="padding:10px 14px;font-weight:600;">{E(pay.AccountHolder)}</td></tr>
                      <tr><td style="padding:10px 14px;color:#666;">Số tiền</td><td align="right" style="padding:10px 14px;font-weight:700;">{Money(o.Total)}</td></tr>
                      <tr><td style="padding:10px 14px;color:#666;">Nội dung</td><td align="right" style="padding:10px 14px;font-weight:700;">{E(o.Code)}</td></tr>
                    </table>
                    """);
                sb.Append(P("Hệ thống tự xác nhận khi tiền vào tài khoản (thường dưới 1 phút) và gửi link tải cho bạn qua mail."));
            }

            sb.Append($"""<p style="margin:20px 0 0;">{Button("Xem đơn hàng", url)}</p>""");
            return new EmailMessage
            {
                To = o.CustomerEmail,
                ToName = o.CustomerName,
                Subject = $"Đơn hàng {o.Code} - Hướng dẫn thanh toán",
                Html = Layout("Đặt hàng thành công", sb.ToString(), baseUrl),
                ThreadId = "order-" + o.Code
            };
        }

        // ---------- 2. Đã nhận tiền (template chưa có link tải, chờ nhân viên gửi) ----------
        public static EmailMessage OrderPaid(Order o, string baseUrl)
        {
            var body = P($"Chào {E(o.CustomerName)}, WEBIX đã nhận được <b>{Money(o.Total)}</b> cho đơn <b>{E(o.Code)}</b>.") +
                       P("Nhân viên đang chuẩn bị file, bạn sẽ nhận được mail kèm link tải ngay khi xong.") +
                       Items(o) +
                       $"""<p style="margin:20px 0 0;">{Button("Xem đơn hàng", $"{baseUrl}/Order/Detail/{o.Code}")}</p>""";
            return new EmailMessage
            {
                To = o.CustomerEmail,
                ToName = o.CustomerName,
                Subject = $"Đơn hàng {o.Code} - Đã nhận thanh toán",
                Html = Layout("Đã nhận thanh toán", body, baseUrl),
                ThreadId = "order-" + o.Code
            };
        }

        // ---------- 3. Hoàn tất: link tải ----------
        public static EmailMessage OrderCompleted(Order o, Dictionary<int, string> downloads, string baseUrl)
        {
            var sb = new StringBuilder();
            sb.Append(P($"Chào {E(o.CustomerName)}, đơn <b>{E(o.Code)}</b> đã hoàn tất. Đây là link tải template của bạn:"));
            sb.Append("""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:8px 0 18px;font-size:14px;">""");
            foreach (var d in o.OrderDetails)
            {
                string? link = d.ProductId != null && downloads.TryGetValue(d.ProductId.Value, out var u) ? u : null;
                sb.Append($"""
                    <tr><td style="padding:12px 0;border-bottom:1px solid #eee;"><b>{E(d.ProductName)}</b><br /><span style="color:#888;font-size:12px;">Giấy phép {E(License.DisplayName(d.License).ToLower())}</span></td>
                    <td align="right" style="padding:12px 0;border-bottom:1px solid #eee;">{(link != null ? Button("Tải về", link) : "<span style=\"color:#888;font-size:12px;\">Nhân viên sẽ gửi riêng</span>")}</td></tr>
                    """);
            }
            sb.Append("</table>");
            sb.Append(P("Link tải luôn có trong mục <b>Đơn hàng của tôi</b> trên website. Cần hỗ trợ cài đặt, cứ trả lời ô chat nhé."));
            sb.Append($"""<p style="margin:20px 0 0;">{Button("Xem đơn hàng", $"{baseUrl}/Order/Detail/{o.Code}")}</p>""");
            return new EmailMessage
            {
                To = o.CustomerEmail,
                ToName = o.CustomerName,
                Subject = $"Đơn hàng {o.Code} - Link tải template",
                Html = Layout("Template của bạn đã sẵn sàng", sb.ToString(), baseUrl),
                ThreadId = "order-" + o.Code
            };
        }

        // ---------- Xác nhận email khi đăng ký ----------
        public static EmailMessage ConfirmEmail(string name, string email, string link, string baseUrl)
        {
            var body = P($"Chào {E(name)}, cảm ơn bạn đã đăng ký tài khoản WEBIX.") +
                       P("Bấm nút bên dưới để xác nhận đây là email của bạn. Link có hiệu lực trong <b>24 giờ</b>.") +
                       $"""<p style="margin:20px 0;">{Button("Xác nhận email", link)}</p>""" +
                       P($"""<span style="color:#888;font-size:12px;">Nút không bấm được? Copy link này vào trình duyệt:<br />{E(link)}</span>""");
            return new EmailMessage
            {
                To = email,
                ToName = name,
                Subject = "Xác nhận email đăng ký WEBIX",
                Html = Layout("Xác nhận email của bạn", body, baseUrl, "Không phải bạn đăng ký? Cứ bỏ qua mail này, tài khoản sẽ không được kích hoạt.")
            };
        }

        public static EmailMessage ResetPassword(string name, string email, string link, int minutes, string baseUrl)
        {
            var body = P($"Chào {E(name)}, WEBIX vừa nhận yêu cầu đặt lại mật khẩu cho tài khoản <b>{E(email)}</b>.") +
                       P($"Bấm nút bên dưới để đặt mật khẩu mới. Link có hiệu lực trong <b>{minutes} phút</b> và chỉ dùng được <b>1 lần</b>.") +
                       $"""<p style="margin:20px 0;">{Button("Đặt lại mật khẩu", link)}</p>""" +
                       P($"""<span style="color:#888;font-size:12px;">Nút không bấm được? Copy link này vào trình duyệt:<br />{E(link)}</span>""");
            return new EmailMessage
            {
                To = email,
                ToName = name,
                Subject = "Đặt lại mật khẩu WEBIX",
                Html = Layout("Đặt lại mật khẩu", body, baseUrl, "Không phải bạn yêu cầu? Cứ bỏ qua mail này, mật khẩu của bạn vẫn giữ nguyên.")
            };
        }

        // ---------- 4. Lịch sử chat khi kết thúc ----------
        private static string ChatBubbles(IEnumerable<(bool fromStaff, string who, string content, string? imageUrl, DateTime at)> messages, string baseUrl)
        {
            var sb = new StringBuilder();
            foreach (var m in messages)
            {
                string align = m.fromStaff ? "left" : "right";
                string bg = m.fromStaff ? "#f0f0f0" : "#111";
                string color = m.fromStaff ? "#111" : "#fff";
                string image = m.imageUrl != null
                    ? $"""<a href="{E(baseUrl + m.imageUrl)}"><img src="{E(baseUrl + m.imageUrl)}" alt="Ảnh" width="200" style="display:block;max-width:200px;border-radius:10px;margin-bottom:4px;" /></a>"""
                    : "";
                string text = string.IsNullOrEmpty(m.content) ? "" :
                    $"""<div style="display:inline-block;max-width:85%;padding:9px 13px;border-radius:14px;background:{bg};color:{color};font-size:14px;line-height:1.5;text-align:left;white-space:pre-wrap;">{E(m.content)}</div>""";
                sb.Append($"""
                    <div style="text-align:{align};margin:0 0 10px;">
                      <div style="color:#999;font-size:11px;margin:0 4px 3px;">{E(m.who)} · {m.at:HH:mm dd/MM}</div>
                      {image}{text}
                    </div>
                    """);
            }
            return sb.ToString();
        }

        public static EmailMessage ChatTranscript(ChatConversation c, List<ChatMessage> messages, string replyTo, string baseUrl)
        {
            var body = P($"Chào {E(c.VisitorName)}, cảm ơn bạn đã trò chuyện với WEBIX. Đây là toàn bộ nội dung cuộc trò chuyện:") +
                       $"""<div style="margin:16px 0 20px;padding:16px;border:1px solid #eee;border-radius:8px;">{ChatBubbles(messages.Select(m => (m.FromStaff, m.FromStaff ? (m.Staff?.Fullname ?? "WEBIX") : "Bạn", m.Content, m.ImageUrl, m.CreatedAt)), baseUrl)}</div>""" +
                       P("<b>Cần hỏi thêm?</b> Chỉ cần <b>trả lời mail này</b>, tin nhắn sẽ chuyển thẳng tới nhân viên và cuộc trò chuyện được mở lại.");
            return new EmailMessage
            {
                To = c.VisitorEmail!,
                ToName = c.VisitorName,
                Subject = $"Lịch sử chat với WEBIX [#{c.Id}]",
                Html = Layout("Lịch sử trò chuyện", body, baseUrl, "Trả lời mail này để tiếp tục trò chuyện với nhân viên WEBIX."),
                ReplyTo = replyTo,
                ThreadId = "chat-" + c.Id
            };
        }

        // ---------- 5. Nhân viên trả lời khi khách không còn ở trên web ----------
        public static EmailMessage ChatStaffReply(ChatConversation c, string staffName, string content, string? imageUrl, string replyTo, string baseUrl)
        {
            var body = P($"Chào {E(c.VisitorName)}, <b>{E(staffName)}</b> vừa trả lời bạn:") +
                       $"""<div style="margin:12px 0 20px;padding:16px;border:1px solid #eee;border-radius:8px;">{ChatBubbles(new[] { (true, staffName, content, imageUrl, DateTime.Now) }, baseUrl)}</div>""" +
                       P("Trả lời mail này để nhắn tiếp, hoặc mở ô chat trên website.");
            return new EmailMessage
            {
                To = c.VisitorEmail!,
                ToName = c.VisitorName,
                Subject = $"Lịch sử chat với WEBIX [#{c.Id}]",
                Html = Layout("Tin nhắn mới từ WEBIX", body, baseUrl, "Trả lời mail này để tiếp tục trò chuyện với nhân viên WEBIX."),
                ReplyTo = replyTo,
                ThreadId = "chat-" + c.Id
            };
        }
    }
}
