using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using WEBIX.Models;
using WEBIX.Security;

// Đọc file .env (chuỗi kết nối DB...) thành biến môi trường.
// Phải gọi TRƯỚC CreateBuilder để builder.Configuration đọc được các biến này.
// TraversePath: tự tìm .env ở thư mục hiện tại hoặc các thư mục cha.
DotNetEnv.Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<WebixdbContext>(options =>
{
    // Lấy từ biến môi trường ConnectionStrings__DefaultConnection (trong file .env)
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Chưa có chuỗi kết nối database. Hãy copy WEBIX/.env.example thành WEBIX/.env rồi sửa Server cho đúng máy.");
    options.UseSqlServer(connectionString);
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";

        // Mỗi request kiểm tra lại tài khoản trong database:
        // nếu bị khóa, bị xóa hoặc đã đổi vai trò → đăng xuất ngay, bắt đăng nhập lại.
        options.Events.OnValidatePrincipal = async context =>
        {
            var idText = context.Principal?.FindFirst("UserId")?.Value;
            var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
            var db = context.HttpContext.RequestServices.GetRequiredService<WebixdbContext>();

            var user = int.TryParse(idText, out var id)
                ? await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id)
                : null;

            if (user == null || !user.IsActive || user.Role != role)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
// Phân quyền theo vai trò (Role). Claim Role được tạo lúc đăng nhập (AccountController.Login).
//   Staff          : mọi nhân viên  → vào trang quản trị, xem dashboard và sản phẩm
//   EditProducts   : Admin gốc, Quản lý, Dev → thêm/sửa sản phẩm
//   DeleteProducts : Admin gốc, Quản lý      → xóa sản phẩm
//   ManageStaff    : chỉ Admin gốc           → tạo/sửa/khóa tài khoản nhân viên
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AppPolicies.Staff, p => p.RequireRole(AppRoles.Staff));
    options.AddPolicy(AppPolicies.EditProducts, p => p.RequireRole(AppRoles.ProductEditors));
    options.AddPolicy(AppPolicies.DeleteProducts, p => p.RequireRole(AppRoles.ProductDeleters));
    options.AddPolicy(AppPolicies.ManageStaff, p => p.RequireRole(AppRoles.SuperAdmin));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();


// Route cho Area (trang quản trị): /Admin → Admin/Dashboard/Index
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();