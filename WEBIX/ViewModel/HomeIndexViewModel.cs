using WEBIX.Models;

namespace WEBIX.ViewModel
{
    // Dữ liệu cho trang chủ (Views/Home/Index.cshtml)
    public class HomeIndexViewModel
    {
        // Danh sách template của trang hiện tại (sau khi lọc, sắp xếp, phân trang)
        public List<Product> Products { get; set; } = new();

        // Top template bán chạy (chỉ hiện khi không lọc)
        public List<Product> Featured { get; set; } = new();

        // Danh mục kèm số lượng template trong mỗi danh mục
        public List<CategoryItem> Categories { get; set; } = new();

        // Bộ lọc người dùng đang chọn
        public string? Q { get; set; }
        public int? CategoryId { get; set; }
        public string Sort { get; set; } = "popular";

        // Phân trang
        public int Page { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalResults { get; set; }

        // Thống kê ở phần hero
        public int TotalTemplates { get; set; }
        public int TotalSold { get; set; }

        // Id các template bán chạy nhất, để gắn nhãn "Bán chạy"
        public HashSet<int> BestSellerIds { get; set; } = new();

        public bool IsFiltering => !string.IsNullOrWhiteSpace(Q) || CategoryId.HasValue;

        public string? CurrentCategoryName =>
            Categories.FirstOrDefault(c => c.Id == CategoryId)?.Name;
    }

    public class CategoryItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
