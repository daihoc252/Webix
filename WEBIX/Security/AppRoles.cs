using System.Security.Claims;

namespace WEBIX.Security
{
    /// <summary>
    /// Các vai trò (Role) của tài khoản. Giá trị lưu ở cột Users.Role.
    /// </summary>
    public static class AppRoles
    {
        public const string SuperAdmin = "SuperAdmin"; // Admin gốc: toàn quyền + quản lý nhân viên
        public const string Manager = "Manager";       // Quản lý: thêm/sửa/xóa sản phẩm
        public const string Dev = "Dev";               // Lập trình viên: thêm/sửa template
        public const string Sales = "Sales";           // Tư vấn bán hàng: chỉ xem
        public const string Customer = "Customer";     // Khách hàng: không vào trang quản trị

        /// <summary>Các vai trò nhân viên mà Admin gốc được phép cấp.</summary>
        public static readonly string[] AssignableStaff = { Manager, Dev, Sales };

        /// <summary>Tất cả vai trò được vào trang quản trị.</summary>
        public static readonly string[] Staff = { SuperAdmin, Manager, Dev, Sales };

        /// <summary>Được thêm/sửa sản phẩm.</summary>
        public static readonly string[] ProductEditors = { SuperAdmin, Manager, Dev };

        /// <summary>Được xóa sản phẩm.</summary>
        public static readonly string[] ProductDeleters = { SuperAdmin, Manager };

        /// <summary>Được thêm/sửa/xóa danh mục.</summary>
        public static readonly string[] CategoryManagers = { SuperAdmin, Manager };

        /// <summary>Được xem khách hàng và đơn hàng, cập nhật trạng thái đơn.</summary>
        public static readonly string[] SalesTeam = { SuperAdmin, Manager, Sales };

        /// <summary>Được khóa/mở khóa, đặt lại mật khẩu khách hàng.</summary>
        public static readonly string[] CustomerManagers = { SuperAdmin, Manager };

        public static bool IsStaff(string? role) => role != null && Staff.Contains(role);

        /// <summary>Tên tiếng Việt để hiển thị.</summary>
        public static string DisplayName(string? role) => role switch
        {
            SuperAdmin => "Admin gốc",
            Manager => "Quản lý",
            Dev => "Lập trình viên",
            Sales => "Tư vấn bán hàng",
            _ => "Khách hàng"
        };

        /// <summary>Mô tả ngắn quyền hạn của từng vai trò.</summary>
        public static string Description(string? role) => role switch
        {
            SuperAdmin => "Toàn quyền, tạo và khóa tài khoản nhân viên",
            Manager => "Sản phẩm, danh mục, đơn hàng, khách hàng",
            Dev => "Thêm và sửa template, không được xóa",
            Sales => "Xử lý đơn hàng, xem khách hàng và sản phẩm",
            _ => "Mua hàng trên website"
        };
    }

    /// <summary>
    /// Tên các policy phân quyền (khai báo trong Program.cs).
    /// Dùng với [Authorize(Policy = AppPolicies.xxx)].
    /// </summary>
    public static class AppPolicies
    {
        public const string Staff = "Staff";                   // vào trang quản trị
        public const string EditProducts = "EditProducts";     // thêm/sửa sản phẩm
        public const string DeleteProducts = "DeleteProducts"; // xóa sản phẩm
        public const string ManageCategories = "ManageCategories"; // thêm/sửa/xóa danh mục
        public const string ViewCustomers = "ViewCustomers";   // xem khách hàng
        public const string ManageCustomers = "ManageCustomers"; // khóa, đặt lại mật khẩu khách
        public const string ManageOrders = "ManageOrders";     // xem + cập nhật đơn hàng
        public const string ManageStaff = "ManageStaff";       // quản lý tài khoản nhân viên
    }

    /// <summary>
    /// Hàm tiện ích để View kiểm tra quyền, ví dụ: @if (User.CanEditProducts()) { ... }
    /// Dùng chung danh sách vai trò với các policy trong Program.cs.
    /// </summary>
    public static class UserPermissions
    {
        public static string? GetRole(this ClaimsPrincipal user) =>
            user.FindFirst(ClaimTypes.Role)?.Value;

        public static bool IsStaff(this ClaimsPrincipal user) =>
            AppRoles.Staff.Any(user.IsInRole);

        public static bool CanEditProducts(this ClaimsPrincipal user) =>
            AppRoles.ProductEditors.Any(user.IsInRole);

        public static bool CanDeleteProducts(this ClaimsPrincipal user) =>
            AppRoles.ProductDeleters.Any(user.IsInRole);

        public static bool CanManageCategories(this ClaimsPrincipal user) =>
            AppRoles.CategoryManagers.Any(user.IsInRole);

        public static bool CanViewCustomers(this ClaimsPrincipal user) =>
            AppRoles.SalesTeam.Any(user.IsInRole);

        public static bool CanManageCustomers(this ClaimsPrincipal user) =>
            AppRoles.CustomerManagers.Any(user.IsInRole);

        public static bool CanManageOrders(this ClaimsPrincipal user) =>
            AppRoles.SalesTeam.Any(user.IsInRole);

        public static bool CanManageStaff(this ClaimsPrincipal user) =>
            user.IsInRole(AppRoles.SuperAdmin);
    }
}
