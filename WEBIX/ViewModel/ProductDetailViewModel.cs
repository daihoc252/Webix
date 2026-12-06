using WEBIX.Models;

namespace WEBIX.ViewModel
{
    // Dữ liệu cho trang chi tiết template (Views/Product/Detail.cshtml)
    public class ProductDetailViewModel
    {
        public Product Product { get; set; } = null!;

        // Template cùng danh mục (hoặc bán chạy nếu danh mục ít template)
        public List<Product> Related { get; set; } = new();

        // Có nằm trong top bán chạy không, để gắn nhãn "Bán chạy"
        public bool IsBestSeller { get; set; }

        // Các công nghệ, tách từ chuỗi "Bootstrap 5 + Chart.js" thành ["Bootstrap 5", "Chart.js"]
        public List<string> Technologies { get; set; } = new();
    }
}
