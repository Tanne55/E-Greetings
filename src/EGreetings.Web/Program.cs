using System.Globalization;
using System.Threading.RateLimiting;
using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var services = builder.Services;

// Log ra màn hình và ra file, mỗi ngày một file trong thư mục logs. File log không theo mức ở appsettings.json,
// nên đặt mức tại đây: nếu ghi mọi địa chỉ truy cập thì mã đặt lại mật khẩu trong link cũng nằm trong file.
builder.Logging.AddFile(Path.Combine(builder.Environment.ContentRootPath, "logs", "app-{Date}.txt"),
    levelOverrides: new Dictionary<string, LogLevel> { ["Microsoft"] = LogLevel.Warning, ["System"] = LogLevel.Warning });

// Hiển thị số và ngày theo kiểu Việt Nam: 50.000, 03/12/2026
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("vi-VN");

// ----- CSDL và tài khoản -----
services.AddDbContext<AppDbContext>(o => o.UseSqlServer(config.GetConnectionString("Default")));
services.AddIdentity<AppUser, IdentityRole>(o =>
    {
        o.User.RequireUniqueEmail = true;
        // FR-05: tối thiểu 8 ký tự gồm chữ và số
        o.Password.RequiredLength = 8;
        o.Password.RequireNonAlphanumeric = o.Password.RequireUppercase = o.Password.RequireLowercase = false;
        // FR-06: sai 5 lần thì khoá tạm 5 phút
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager<AppSignInManager>()
    .AddPasswordValidator<LetterPasswordValidator>()
    .AddErrorDescriber<VietnameseIdentityErrors>()
    .AddDefaultTokenProviders();
// Kiểm tra lại phiên mỗi phút để người bị Admin khoá sớm bị đăng xuất
services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

// Chỉ bật Google khi đã có khoá; không có khoá thì nút Google tự ẩn
if (config["Authentication:Google:ClientId"] is { Length: > 0 } clientId)
    services.AddAuthentication().AddGoogle(o =>
    {
        o.ClientId = clientId;
        o.ClientSecret = config["Authentication:Google:ClientSecret"]!;
    });

// ----- Dịch vụ của ứng dụng -----
services.Configure<SmtpOptions>(config.GetSection("Email:Smtp"));
services.Configure<R2Options>(config.GetSection("Storage:R2"));
services.Configure<PlanOptions>(config.GetSection("Subscription"));
services.Configure<SepayOptions>(config.GetSection("Sepay"));

services.AddSingleton(TimeProvider.System);
services.AddSingleton<VnClock>();
if (config.GetSection("Storage:R2").Get<R2Options>() is { Enabled: true }) services.AddSingleton<IFileStorage, R2FileStorage>();
else services.AddSingleton<IFileStorage, LocalFileStorage>();
if (config.GetSection("Email:Smtp").Get<SmtpOptions>() is { Enabled: true }) services.AddScoped<IMailer, SmtpMailer>();
else services.AddScoped<IMailer, OutboxMailer>();
services.AddScoped<DbSeeder>();
services.AddScoped<ExternalLoginService>();
services.AddScoped<CardEmail>();
services.AddScoped<CardService>();
services.AddScoped<SubscriptionService>();
services.AddScoped<PaymentService>();
services.AddScoped<DailyCardRunner>();
services.AddScoped<ReportService>();
if (config.GetValue("DailyCards:Enabled", true)) services.AddHostedService<DailyCardJob>();

// ----- Trang web -----
services.AddControllersWithViews(o =>
{
    // Mọi form POST đều phải có mã chống giả mạo
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    // Câu báo lỗi do mỗi ô tự khai báo bằng tiếng Việt, không dùng câu tiếng Anh mặc định
    o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    o.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, _) => "Giá trị không hợp lệ.");
    o.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(_ => "Chỉ nhập số.");
    o.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Không được để trống.");
});

// Chống gửi dồn dập các form gửi thư: 10 lần mỗi phút cho một người (hoặc một địa chỉ mạng nếu chưa đăng nhập)
services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("forms", http => RateLimitPartition.GetFixedWindowLimiter(
        http.User.Identity?.Name ?? http.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// Tạo hoặc nâng cấp CSDL và dữ liệu mẫu khi khởi động
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
// Trang lỗi thân thiện cho 403, 404, 429
app.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");
app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    // Trình duyệt không được đoán kiểu file, tránh chạy nhầm file tải lên
    OnPrepareResponse = c => c.Context.Response.Headers.XContentTypeOptions = "nosniff"
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllerRoute("admin", "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();

/// <summary>Khai báo để project test khởi động được ứng dụng.</summary>
public partial class Program;
