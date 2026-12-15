using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;

namespace EGreetings.Tests;

/// <summary>Đồng hồ giả: test tự đặt ngày giờ theo giờ Việt Nam.</summary>
public class FakeTime : TimeProvider
{
    public DateTime VnNow { get; set; } = new(2026, 12, 3, 9, 0, 0);
    public override DateTimeOffset GetUtcNow() => new(VnNow.AddHours(-7), TimeSpan.Zero);
}

/// <summary>Hộp thư giả: giữ lại thư đã gửi, và báo lỗi với địa chỉ bắt đầu bằng "fail".</summary>
public class FakeMailer : IMailer
{
    public List<MimeMessage> Sent { get; } = [];
    /// <summary>Giả lập một hộp thư hỏng để thử trường hợp gửi lỗi.</summary>
    public Task SendAsync(MimeMessage message, CancellationToken ct = default)
    {
        if (message.To.Mailboxes.First().Address.StartsWith("fail")) throw new InvalidOperationException("Hộp thư không tồn tại");
        Sent.Add(message);
        return Task.CompletedTask;
    }
}

/// <summary>Khởi động ứng dụng thật trên một CSDL SQL Server tạm, xóa CSDL khi chạy xong.</summary>
public class AppFixture : WebApplicationFactory<Program>
{
    private readonly string _database = "EGreetings_Test_" + Guid.NewGuid().ToString("N")[..8];
    public FakeTime Time { get; } = new();
    public FakeMailer Mail { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Môi trường riêng để không đọc User Secrets thật của máy
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", $"Server=localhost;Database={_database};Trusted_Connection=True;TrustServerCertificate=True");
        builder.UseSetting("DailyCards:Enabled", "false");
        builder.UseSetting("Seed:AdminEmail", "admin@test.com");
        builder.UseSetting("Seed:AdminPassword", "admin-test-1");
        // Có khoá webhook nhưng chưa có số tài khoản: webhook chạy, form vẫn dùng ô nhập mã giao dịch như cũ
        builder.UseSetting("Sepay:ApiKey", "sepay-test-key");
        // Không dùng tài khoản ngân hàng thật trong appsettings.json của máy đang chạy test
        builder.UseSetting("Subscription:BankName", "");
        builder.UseSetting("Subscription:AccountNumber", "");
        builder.UseSetting("Subscription:AccountName", "");
        builder.ConfigureTestServices(s =>
        {
            s.AddSingleton<TimeProvider>(Time);
            s.AddSingleton<IMailer>(Mail);
        });
    }

    /// <summary>Chạy một đoạn test trong phạm vi dịch vụ mới, giống như một lượt truy cập mới.</summary>
    public async Task<T> Run<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <summary>Mỗi test dùng một tài khoản mới nên không ảnh hưởng nhau.</summary>
    public async Task<AppUser> NewUser(string? email = null, string password = "matkhau123")
    {
        email ??= $"u{Guid.NewGuid():N}@x.com";
        await Run<UserManager<AppUser>, int>(async users =>
        {
            var user = new AppUser { UserName = email, Email = email, FullName = "Người Thử" };
            Assert.True((await users.CreateAsync(user, password)).Succeeded);
            await users.AddToRoleAsync(user, DbSeeder.UserRole);
            return 0;
        });
        return await Run<AppDbContext, AppUser>(db => db.Users.SingleAsync(u => u.Email == email));
    }

    /// <summary>Tạo một gói chờ duyệt với 10 người nhận.</summary>
    public async Task<int> NewPackage(AppUser user, SubscriptionMode mode = SubscriptionMode.Auto, params int[] templates)
    {
        var (id, _, error) = await Run<SubscriptionService, (int, string, string?)>(s => s.SaveAsync(user.Id,
            new PackageInput(Emails(10), mode, templates, "Chúc một ngày vui", new TimeOnly(8, 0))));
        Assert.Null(error);
        return id;
    }

    /// <summary>Trả một tháng bằng chuyển khoản, SePay báo tiền vào ngay.</summary>
    public async Task PayBySepay(int id)
    {
        Assert.Null(await Run<PaymentService, string?>(s => s.OpenTransferAsync(id)));
        var code = (await Package(id)).Payments.Single(p => p.Status == PaymentStatus.Pending).PayCode!;
        var transfer = new SepayTransfer(Random.Shared.NextInt64(1, long.MaxValue), "MBBank", null, null, null, code, "in", 50_000, "FT1");
        Assert.Equal(SepayOutcome.Approved, await Run<PaymentService, SepayOutcome>(s => s.RecordSepayAsync(transfer)));
    }

    public static string Emails(int count) => string.Join("\n", Enumerable.Range(1, count).Select(i => $"r{i}@x.com"));

    /// <summary>Đọc lại gói từ CSDL cùng các khoản thanh toán để kiểm tra kết quả.</summary>
    public Task<Subscription> Package(int id) => Run<AppDbContext, Subscription>(db =>
        db.Subscriptions.Include(s => s.Payments).Include(s => s.Recipients).SingleAsync(s => s.SubscriptionId == id));

    /// <summary>Xóa CSDL tạm sau khi mọi test chạy xong.</summary>
    public override async ValueTask DisposeAsync()
    {
        await Run<AppDbContext, bool>(db => db.Database.EnsureDeletedAsync());
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}

/// <summary>Các lớp test dùng chung một ứng dụng và chạy lần lượt.</summary>
[CollectionDefinition("app")]
public class AppCollection : ICollectionFixture<AppFixture>;
