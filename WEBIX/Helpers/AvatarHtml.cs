using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace WEBIX.Helpers
{
    /// <summary>
    /// Vẽ avatar trong view: có ảnh thì hiện ảnh, chưa có thì hiện chữ cái đầu của tên.
    /// Cách dùng: @Html.Avatar(User.GetAvatar(), User.Identity?.Name, "wx-avatar")
    /// </summary>
    public static class AvatarHtml
    {
        /// <summary>Chữ cái đại diện: tên người Việt lấy chữ cuối ("Nguyễn Văn An" → "A").</summary>
        public static string Initial(string? name)
        {
            var words = (name ?? "").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return words.Length == 0 ? "?" : words[^1][..1].ToUpper();
        }

        public static IHtmlContent Avatar(this IHtmlHelper html, string? avatarUrl, string? name, string cssClass = "wx-avatar")
        {
            var enc = HtmlEncoder.Default;
            if (!string.IsNullOrEmpty(avatarUrl))
                return new HtmlString($"<span class=\"{enc.Encode(cssClass)} has-img\"><img src=\"{enc.Encode(avatarUrl)}\" alt=\"\" /></span>");

            return new HtmlString($"<span class=\"{enc.Encode(cssClass)}\">{enc.Encode(Initial(name))}</span>");
        }
    }
}
