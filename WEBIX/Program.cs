using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using WEBIX.Hubs;
using WEBIX.Models;
using WEBIX.Security;

// Đọc file .env (chuỗi kết nối DB...) thành biến môi trường.
// Phải gọi TRƯỚC CreateBuilder để builder.Configuration đọc được các biến này.
// TraversePath: tự tìm .env ở thư mục hiện tại hoặc các thư mục cha.
DotNetEnv.Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Đa ngôn ngữ (Tiếng Việt / English): bản dịch ở Resources/en.json, xem Localization/JsonStringLocalizer.cs
builder.Services.AddSingleton<Microsoft.Extensions.Localization.IStringLocalizerFactory, WEBIX.Localization.JsonStringLocalizerFactory>();
builder.Services.AddLocalization();
// Xuất chữ có dấu nguyên dạng (không đổi thành &#x...;) khi in @T[...] ra HTML
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));
builder.Services.AddControllersWithViews()
    .AddViewLocalization(Microsoft.AspNetCore.Mvc.Razor.LanguageViewLocationExpanderFormat.Suffix)   // Terms.en.cshtml = bản tiếng Anh của Terms.cshtml
    .AddDataAnnotationsLocalization(o => o.DataAnnotationLocalizerProvider =
        (_, factory) => factory.Create(typeof(WEBIX.Localization.SharedResource)));   // dịch ErrorMessage / Display(Name)
builder.Services.Configure<RequestLocalizationOptions>(o =>
{
    // Định dạng số tiền, ngày tháng luôn theo kiểu Việt Nam (VNĐ); chỉ chữ hiển thị đổi theo ngôn ngữ
    o.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture("vi-VN", WEBIX.Localization.Languages.Default);
    o.SupportedCultures = new[] { new System.Globalization.CultureInfo("vi-VN") };
    o.SupportedUICultures = WEBIX.Localization.Languages.Supported.Select(c => new System.Globalization.CultureInfo(c)).ToList();
    // Chỉ đổi ngôn ngữ khi khách tự chọn (cookie wx-lang), không tự đoán theo trình duyệt
    o.RequestCultureProviders = new List<Microsoft.AspNetCore.Localization.IRequestCultureProvider>
    {
        new Microsoft.AspNetCore.Localization.CookieRequestCultureProvider { CookieName = WEBIX.Localization.Languages.CookieName },
    };
});

// Chat trực tuyến (SignalR). ChatPresence: theo dõi nhân viên đang online, dùng chung toàn app.
builder.Services.AddSignalR();

// Thông tin nhận tiền (appsettings.json → "Payment") cho trang thanh toán
builder.Services.Configure<WEBIX.ViewModel.PaymentSettings>(builder.Configuration.GetSection("Payment"));
builder.Services.AddSingleton<ChatPresence>();

// Mail tự động (Gmail): cấu hình "Mail" + "App" lấy từ .env (Mail__Username, Mail__Password, App__BaseUrl...)
//   EmailSenderService : gửi mail trong hàng đợi (chưa cấu hình Gmail → lưu file .eml vào App_Data/mails)
//   ChatInboxService   : đọc mail khách trả lời lịch sử chat → đưa vào cuộc chat
//   OrderWorkflow      : đổi trạng thái đơn + gửi mail (dùng ở thanh toán, webhook ngân hàng, trang admin)
builder.Services.Configure<WEBIX.Services.Mail.MailSettings>(builder.Configuration.GetSection("Mail"));
builder.Services.Configure<WEBIX.Services.Mail.AppSettings>(builder.Configuration.GetSection("App"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<WEBIX.Services.Mail.EmailQueue>();
builder.Services.AddHostedService<WEBIX.Services.Mail.EmailSenderService>();
builder.Services.AddHostedService<WEBIX.Services.Mail.ChatInboxService>();
builder.Services.AddSingleton<WEBIX.Services.DownloadLinks>();   // link tải file template có chữ ký
builder.Services.AddScoped<WEBIX.Services.OrderWorkflow>();
builder.Services.AddScoped<WEBIX.Services.PaymentMatcher>();   // tiền vào → khớp đơn (webhook SePay)
builder.Services.AddScoped<WEBIX.Services.ChatMailer>();
builder.Services.AddScoped<WEBIX.Services.WishlistStore>();   // danh sách yêu thích ♥ (database / cookie)

builder.Services.AddDbContext<WebixdbContext>(options =>
{
    // Lấy từ biến môi trường ConnectionStrings__DefaultConnection (trong file .env)
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Chưa có chuỗi kết nối database. Hãy copy WEBIX/.env.example thành WEBIX/.env rồi sửa Server cho đúng máy.");
    options.UseSqlServer(connectionString);
});

builder.Services.AddMemoryCache();   // chống bấm "Gửi lại mail xác nhận" liên tục

var auth = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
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
    })
    // Cookie tạm giữ thông tin Google trả về, AccountController.ExternalCallback đọc xong là xóa
    .AddCookie(ExternalAuth.Scheme, options =>
    {
        options.Cookie.Name = ".WEBIX.External";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
    });

// Đăng nhập bằng Google: chỉ bật khi .env có Authentication__Google__ClientId + ClientSecret
// (tạo ở console.cloud.google.com, xem hướng dẫn trong .env.example)
var googleId = builder.Configuration["Authentication:Google:ClientId"];
var googleSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleId) && !string.IsNullOrWhiteSpace(googleSecret))
{
    auth.AddGoogle(ExternalAuth.Google, options =>
    {
        options.ClientId = googleId;
        options.ClientSecret = googleSecret;
        options.SignInScheme = ExternalAuth.Scheme;
        options.CallbackPath = "/signin-google";      // khai báo URL này ở Google Cloud Console
    });
}
// Phân quyền theo vai trò (Role). Claim Role được tạo lúc đăng nhập (AccountController.Login).
//   Staff          : mọi nhân viên  → vào trang quản trị, xem dashboard và sản phẩm
//   EditProducts   : Admin gốc, Quản lý, Dev → thêm/sửa sản phẩm
//   DeleteProducts : Admin gốc, Quản lý      → xóa sản phẩm
//   ManageCategories: Admin gốc, Quản lý            → thêm/sửa/xóa danh mục
//   ViewCustomers  : Admin gốc, Quản lý, Tư vấn → xem khách hàng
//   ManageCustomers: Admin gốc, Quản lý         → khóa, đặt lại mật khẩu khách
//   ManageOrders   : Admin gốc, Quản lý, Tư vấn → xem + cập nhật đơn hàng
//   ManageStaff    : chỉ Admin gốc           → tạo/sửa/khóa tài khoản nhân viên
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AppPolicies.Staff, p => p.RequireRole(AppRoles.Staff));
    options.AddPolicy(AppPolicies.EditProducts, p => p.RequireRole(AppRoles.ProductEditors));
    options.AddPolicy(AppPolicies.DeleteProducts, p => p.RequireRole(AppRoles.ProductDeleters));
    options.AddPolicy(AppPolicies.ManageCategories, p => p.RequireRole(AppRoles.CategoryManagers));
    options.AddPolicy(AppPolicies.ViewCustomers, p => p.RequireRole(AppRoles.SalesTeam));
    options.AddPolicy(AppPolicies.ManageCustomers, p => p.RequireRole(AppRoles.CustomerManagers));
    options.AddPolicy(AppPolicies.ManageOrders, p => p.RequireRole(AppRoles.SalesTeam));
    options.AddPolicy(AppPolicies.ManageStaff, p => p.RequireRole(AppRoles.SuperAdmin));
});

var app = builder.Build();

// Mật khẩu cũ còn lưu dạng chữ thường → băm lại 1 lần (Security/Passwords.cs)
using (var scope = app.Services.CreateScope())
{
    var count = await Passwords.MigrateLegacyAsync(scope.ServiceProvider.GetRequiredService<WebixdbContext>());
    if (count > 0) app.Logger.LogInformation("Đã băm lại {Count} mật khẩu cũ", count);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRequestLocalization();   // đọc cookie ngôn ngữ
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();


// Route cho Area (trang quản trị): /Admin → Admin/Dashboard/Index
// Kết nối chat realtime: trình duyệt nối tới /hubs/chat
app.MapHub<ChatHub>("/hubs/chat");

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();