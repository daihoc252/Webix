using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using WEBIX.Localization;

namespace WEBIX.Controllers
{
    /// <summary>
    /// Đổi ngôn ngữ website: /Language/Set?lang=en&amp;returnUrl=/Cart
    /// Lựa chọn lưu trong cookie wx-lang 1 năm (xem cấu hình RequestLocalization trong Program.cs).
    /// </summary>
    public class LanguageController : Controller
    {
        [HttpGet]
        public IActionResult Set(string? lang, string? returnUrl)
        {
            var code = Languages.Supported.Contains(lang) ? lang! : Languages.Default;

            Response.Cookies.Append(Languages.CookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture("vi-VN", code)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = Request.IsHttps,
                });

            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
        }
    }
}
