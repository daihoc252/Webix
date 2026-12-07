namespace WEBIX.Helpers
{
    /// <summary>
    /// Lưu ảnh người dùng tải lên vào wwwroot/uploads/{thư mục}.
    /// Dùng cho ảnh gửi trong chat (Controllers/ChatController.cs) và ảnh đại diện (AccountController).
    /// </summary>
    public static class ImageUpload
    {
        public const string ChatFolder = "uploads/chat";
        public const string AvatarFolder = "uploads/avatars";

        /// <summary>Kiểm tra "chữ ký" đầu file để chắc chắn là ảnh thật, không tin vào đuôi file.</summary>
        public static string? DetectExtension(byte[] h)
        {
            if (h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
            if (h.Length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47) return ".png";
            if (h.Length >= 6 && h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38) return ".gif";
            if (h.Length >= 12 && h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46
                && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50) return ".webp";
            return null;
        }

        /// <summary>
        /// Lưu ảnh. Trả về (đường dẫn, null) nếu thành công, (null, lỗi) nếu không hợp lệ.
        /// Tên file là chuỗi ngẫu nhiên, không dùng tên file người dùng gửi.
        /// </summary>
        public static async Task<(string? Url, string? Error)> SaveAsync(IFormFile? file, string webRoot, string folder, long maxBytes)
        {
            if (file == null || file.Length == 0) return (null, "Chưa chọn ảnh.");
            if (file.Length > maxBytes) return (null, $"Ảnh tối đa {maxBytes / 1024 / 1024} MB.");

            var header = new byte[12];
            await using (var s = file.OpenReadStream())
                _ = await s.ReadAsync(header);

            var ext = DetectExtension(header);
            if (ext == null) return (null, "Chỉ nhận ảnh JPG, PNG, GIF hoặc WEBP.");

            var dir = Path.Combine(webRoot, folder);
            Directory.CreateDirectory(dir);
            var name = Guid.NewGuid().ToString("N") + ext;

            await using (var target = File.Create(Path.Combine(dir, name)))
                await file.CopyToAsync(target);

            return ("/" + folder + "/" + name, null);
        }

        /// <summary>Đường dẫn có đúng là file nằm trong wwwroot/{folder} không (chống "../").</summary>
        public static bool IsInFolder(string? url, string webRoot, string folder)
        {
            if (string.IsNullOrEmpty(url) || url.Length > 300) return false;
            var prefix = "/" + folder + "/";
            if (!url.StartsWith(prefix)) return false;
            var name = url[prefix.Length..];
            if (name.Length == 0 || name.Contains('/') || name.Contains('\\') || name.Contains("..")) return false;
            return File.Exists(Path.Combine(webRoot, folder, name));
        }

        /// <summary>Xóa file cũ (ví dụ ảnh đại diện trước đó). Bỏ qua nếu không phải file trong thư mục.</summary>
        public static void Delete(string? url, string webRoot, string folder)
        {
            if (!IsInFolder(url, webRoot, folder)) return;
            try { File.Delete(Path.Combine(webRoot, folder, url![(folder.Length + 2)..])); }
            catch (IOException) { /* file đang bị dùng: bỏ qua */ }
        }
    }
}
