using WEBIX.Models;

namespace WEBIX.Helpers
{
    /// <summary>
    /// Phân biệt loại sản phẩm để trang chi tiết / card hiển thị cho đúng:
    ///   - Template website (mặc định)
    ///   - Tool: tiện ích trình duyệt, phần mềm nhỏ… = sản phẩm thuộc danh mục tên "Tool"
    ///   - Miễn phí: giá 0đ → không cho vào giỏ, có nút "Tải miễn phí" (DownloadController.Free)
    ///
    /// Mô tả sản phẩm (Products.Description): dòng đầu là mô tả ngắn hiện trên card,
    /// các dòng sau bắt đầu bằng "- " là danh sách tính năng hiện ở tab "Tính năng".
    /// </summary>
    public static class ProductKind
    {
        public const string ToolCategory = "Tool";

        public static bool IsTool(Product p) =>
            string.Equals(p.Category?.Name?.Trim(), ToolCategory, StringComparison.OrdinalIgnoreCase);

        public static bool IsFree(Product p) => p.Price <= 0;

        private static IEnumerable<string> Lines(string? description) =>
            (description ?? "").Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);

        /// <summary>Mô tả ngắn: dòng đầu tiên không phải gạch đầu dòng.</summary>
        public static string Summary(string? description) =>
            Lines(description).FirstOrDefault(l => !l.StartsWith("- ")) ?? "";

        /// <summary>Các dòng "- ..." trong mô tả.</summary>
        public static List<string> Features(string? description) =>
            Lines(description).Where(l => l.StartsWith("- ")).Select(l => l[2..].Trim()).ToList();
    }
}
