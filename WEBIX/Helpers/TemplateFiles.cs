namespace WEBIX.Helpers
{
    /// <summary>
    /// File template (.zip/.rar/.7z) admin tải lên ở form sản phẩm.
    /// Lưu trong App_Data/templates — NGOÀI wwwroot nên không có đường dẫn công khai,
    /// khách chỉ tải được qua Controllers/DownloadController.cs (cần link có chữ ký của đơn đã hoàn tất).
    /// </summary>
    public static class TemplateFiles
    {
        public const long MaxBytes = 200L * 1024 * 1024;   // 200 MB

        // Đuôi file + chữ ký byte đầu file (chống đổi đuôi file lạ thành .zip)
        private static readonly Dictionary<string, byte[]> Signatures = new()
        {
            [".zip"] = new byte[] { 0x50, 0x4B },                          // PK
            [".rar"] = new byte[] { 0x52, 0x61, 0x72, 0x21 },              // Rar!
            [".7z"] = new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C }   // 7z¼¯'
        };

        public static string Folder(IWebHostEnvironment env) => Path.Combine(env.ContentRootPath, "App_Data", "templates");

        /// <summary>Đường dẫn file trên ổ đĩa; null nếu tên không hợp lệ hoặc file không còn.</summary>
        public static string? PathOf(IWebHostEnvironment env, string? stored)
        {
            if (string.IsNullOrWhiteSpace(stored) || stored != Path.GetFileName(stored)) return null;   // chặn ../
            var path = Path.Combine(Folder(env), stored);
            return File.Exists(path) ? path : null;
        }

        /// <summary>Lưu file. Trả về (tên đã lưu, null) hoặc (null, thông báo lỗi).</summary>
        public static async Task<(string? stored, string? error)> SaveAsync(IFormFile file, IWebHostEnvironment env)
        {
            if (file.Length == 0) return (null, "File trống.");
            if (file.Length > MaxBytes) return (null, "File quá lớn (tối đa 200 MB). File lớn hơn thì dùng link Google Drive.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!Signatures.TryGetValue(ext, out var magic)) return (null, "Chỉ nhận file nén .zip, .rar hoặc .7z.");

            var head = new byte[magic.Length];
            await using (var s = file.OpenReadStream())
            {
                if (await s.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false) < head.Length || !head.SequenceEqual(magic))
                    return (null, $"File không đúng định dạng {ext}.");
            }

            Directory.CreateDirectory(Folder(env));
            var stored = $"{Guid.NewGuid():N}{ext}";
            await using (var target = File.Create(Path.Combine(Folder(env), stored)))
                await file.CopyToAsync(target);
            return (stored, null);
        }

        public static void Delete(IWebHostEnvironment env, string? stored)
        {
            var path = PathOf(env, stored);
            if (path != null) File.Delete(path);
        }

        /// <summary>Tên file khi khách tải về: "startup-landing.zip".</summary>
        public static string DownloadName(string productName, string stored)
        {
            var slug = System.Text.RegularExpressions.Regex.Replace(
                RemoveDiacritics(productName).ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
            return (slug.Length == 0 ? "template" : slug) + Path.GetExtension(stored);
        }

        private static string RemoveDiacritics(string text)
        {
            var normalized = text.Replace('đ', 'd').Replace('Đ', 'D').Normalize(System.Text.NormalizationForm.FormD);
            return new string(normalized.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                                                    != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray());
        }
    }
}
