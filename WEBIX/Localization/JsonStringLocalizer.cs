using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Localization;

namespace WEBIX.Localization
{
    /// <summary>
    /// Lớp đánh dấu cho bộ dịch dùng chung: @inject IStringLocalizer&lt;SharedResource&gt; T
    /// </summary>
    public class SharedResource { }

    /// <summary>
    /// Ngôn ngữ của website. Tiếng Việt là ngôn ngữ gốc: chữ trong code/view viết bằng tiếng Việt,
    /// bản dịch tiếng Anh nằm ở Resources/en.json dạng { "chữ tiếng Việt": "English text" }.
    /// Thêm ngôn ngữ mới: thêm mã vào Supported + tạo Resources/&lt;mã&gt;.json.
    /// </summary>
    public static class Languages
    {
        public const string Default = "vi";
        public static readonly string[] Supported = { "vi", "en" };
        public const string CookieName = "wx-lang";

        public static string Current => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        public static bool IsEnglish => Current == "en";

        public static string Label(string code) => code == "en" ? "English" : "Tiếng Việt";
    }

    /// <summary>
    /// Đọc Resources/&lt;ngôn ngữ&gt;.json. Không có bản dịch → trả lại nguyên chữ tiếng Việt.
    /// File được đọc lại khi bị sửa (không cần chạy lại web).
    /// </summary>
    public class JsonStringLocalizerFactory : IStringLocalizerFactory
    {
        private readonly string _folder;
        private readonly ILogger<JsonStringLocalizerFactory> _log;
        private readonly ConcurrentDictionary<string, (DateTime Stamp, Dictionary<string, string> Map)> _cache = new();

        public JsonStringLocalizerFactory(IWebHostEnvironment env, ILogger<JsonStringLocalizerFactory> log)
        {
            _folder = Path.Combine(env.ContentRootPath, "Resources");
            _log = log;
        }

        public IStringLocalizer Create(Type resourceSource) => new JsonStringLocalizer(this);
        public IStringLocalizer Create(string baseName, string location) => new JsonStringLocalizer(this);

        internal Dictionary<string, string>? Table(string lang)
        {
            if (lang == Languages.Default) return null;
            var path = Path.Combine(_folder, lang + ".json");
            if (!File.Exists(path)) return null;

            var stamp = File.GetLastWriteTimeUtc(path);
            if (_cache.TryGetValue(lang, out var hit) && hit.Stamp == stamp) return hit.Map;

            try
            {
                using var stream = File.OpenRead(path);
                var map = JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? new();
                _cache[lang] = (stamp, map);
                return map;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Không đọc được file dịch {Path}", path);
                return hit.Map;
            }
        }
    }

    public class JsonStringLocalizer : IStringLocalizer
    {
        private readonly JsonStringLocalizerFactory _factory;

        public JsonStringLocalizer(JsonStringLocalizerFactory factory) => _factory = factory;

        public LocalizedString this[string name]
        {
            get
            {
                var table = _factory.Table(Languages.Current);
                if (table != null && table.TryGetValue(name, out var value) && !string.IsNullOrEmpty(value))
                    return new LocalizedString(name, value, false);
                return new LocalizedString(name, name, table != null);
            }
        }

        public LocalizedString this[string name, params object[] arguments]
        {
            get
            {
                var s = this[name];
                return new LocalizedString(name, string.Format(CultureInfo.CurrentCulture, s.Value, arguments), s.ResourceNotFound);
            }
        }

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            (_factory.Table(Languages.Current) ?? new()).Select(p => new LocalizedString(p.Key, p.Value, false));
    }
}

namespace WEBIX.Localization
{
    using System.Text.Encodings.Web;
    using Microsoft.AspNetCore.Html;

    public static class LocalizerHtmlExtensions
    {
        /// <summary>
        /// Câu có thẻ HTML + giá trị chèn vào: @T.Html("Gửi tới &lt;strong&gt;{0}&lt;/strong&gt;.", Model)
        /// Câu dịch (của mình, trong en.json) giữ nguyên HTML; giá trị chèn vào luôn được mã hóa an toàn.
        /// </summary>
        public static IHtmlContent Html(this IStringLocalizer t, string key, params object?[] args)
        {
            var safe = args.Select(a => a is IHtmlContent h ? Render(h) : HtmlEncoder.Default.Encode(a?.ToString() ?? "")).ToArray<object>();
            return new HtmlString(string.Format(System.Globalization.CultureInfo.CurrentCulture, t[key].Value, safe));
        }

        private static string Render(IHtmlContent h)
        {
            using var w = new StringWriter();
            h.WriteTo(w, HtmlEncoder.Default);
            return w.ToString();
        }
    }
}
