using WEBIX.Models;

namespace WEBIX.ViewModel.Admin
{
    // Dữ liệu cho trang tổng quan quản trị (Areas/Admin/Views/Dashboard/Index.cshtml)
    public class DashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalSold { get; set; }
        public int TotalUsers { get; set; }
        public int TotalAdmins { get; set; }
        public int TotalCategories { get; set; }

        // Đơn hàng
        public decimal Revenue { get; set; }              // tổng tiền đơn đã thanh toán + hoàn tất
        public int PaidOrders { get; set; }               // số đơn tính doanh thu
        public int PendingOrders { get; set; }            // chờ thanh toán
        public int WaitingDelivery { get; set; }          // đã thanh toán, chờ gửi file
        public List<Order> RecentOrders { get; set; } = new();

        public List<Product> TopProducts { get; set; } = new();
        public List<CategoryStat> CategoryStats { get; set; } = new();
        public List<User> NewestUsers { get; set; } = new();
    }

    public class CategoryStat
    {
        public string Name { get; set; } = string.Empty;
        public int Products { get; set; }
        public int Sold { get; set; }
    }
}
