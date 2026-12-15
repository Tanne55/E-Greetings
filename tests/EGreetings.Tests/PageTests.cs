using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text.RegularExpressions;
using EGreetings.Web.Data;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Tests;

/// <summary>Đi qua các trang như trình duyệt: có cookie, có mã chống giả mạo.</summary>
[Collection("app")]
public partial class PageTests
{
    private readonly AppFixture app;
    private readonly HttpClient http;

    public PageTests(AppFixture fixture)
    {
        app = fixture;
        app.Time.VnNow = new(2026, 12, 3, 9, 0, 0);
        http = app.CreateClient(new() { AllowAutoRedirect = false });
    }

    [GeneratedRegex("""name="__RequestVerificationToken" type="hidden" value="([^"]+)""")]
    private static partial Regex Token();

    /// <summary>Mở trang để lấy mã chống giả mạo rồi gửi form.</summary>
    private async Task<HttpResponseMessage> Post(string page, string? action, params (string Key, string Value)[] fields)
    {
        var token = Token().Match(await http.GetStringAsync(page)).Groups[1].Value;
        return await http.PostAsync(action ?? page, new FormUrlEncodedContent(
            fields.Select(f => KeyValuePair.Create(f.Key, f.Value)).Append(new("__RequestVerificationToken", token))));
    }

    private async Task<HttpResponseMessage> Login(string email, string password, string query = "") =>
        await Post("/Account/Login" + query, null, ("Email", email), ("Password", password));

    private async Task LoginAdmin() => Assert.Equal("/Admin", (await Login("admin@test.com", "admin-test-1")).Headers.Location!.ToString());

    [Theory]
    [InlineData("/", 200)]
    [InlineData("/Category/sinh-nhat", 200)]
    [InlineData("/Category/sinh-nhat?q=b%C3%B3ng&page=99", 200)]
    [InlineData("/Template/1", 200)]
    [InlineData("/Feedback", 200)]
    [InlineData("/Account/Login", 200)]
    [InlineData("/Account/Register", 200)]
    [InlineData("/Account/ForgotPassword", 200)]
    [InlineData("/Category/khong-co", 404)]
    [InlineData("/Template/99999", 404)]
    public async Task Public_pages(string url, int status) => Assert.Equal(status, (int)(await http.GetAsync(url)).StatusCode);

    [Fact]
    public async Task Hidden_template_returns_404()
    {
        Task Set(bool active) => app.Run<AppDbContext, int>(db => db.Templates.Where(t => t.TemplateId == 2).ExecuteUpdateAsync(u => u.SetProperty(t => t.IsActive, active)));
        await Set(false);
        var response = await http.GetAsync("/Template/2");
        await Set(true);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public static TheoryData<string> AdminPages =>
    [
        "/Admin", "/Admin/Categories", "/Admin/Categories/Edit/1", "/Admin/Categories/Edit", "/Admin/Templates", "/Admin/Templates/Edit/1",
        "/Admin/Templates/Edit", "/Admin/Payments", "/Admin/Payments?done=true", "/Admin/Subscriptions", "/Admin/Transactions?from=2026-12-01&to=2026-12-31&status=Sent&source=auto&q=x",
        "/Admin/Feedbacks?unread=true", "/Admin/Users", "/Admin/Reports", "/Admin/Reports/Csv"
    ];

    [Theory, MemberData(nameof(AdminPages))]
    public async Task Admin_pages_open_for_admin_only(string url)
    {
        Assert.Contains("/Account/Login", (await http.GetAsync(url)).Headers.Location!.ToString());
        var user = await app.NewUser();
        await Login(user.Email!, "matkhau123");
        Assert.Contains("/Account/AccessDenied", (await http.GetAsync(url)).Headers.Location!.ToString());
        await Post("/", "/Account/Logout");
        await LoginAdmin();
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Register_signs_in_and_never_redirects_to_another_site()
    {
        var response = await Post("/Account/Register?returnUrl=https://evil.com", null, ("FullName", "An"), ("Email", $"{Guid.NewGuid():N}@x.com"),
            ("Password", "matkhau123"), ("ConfirmPassword", "matkhau123"), ("ReturnUrl", "https://evil.com"));
        Assert.Equal("/", response.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/Card/Personalize/1")).StatusCode);
    }

    [Fact]
    public async Task Locked_user_cannot_sign_in_and_package_stops()
    {
        var user = await app.NewUser();
        var package = await app.NewPackage(user);
        await LoginAdmin();
        await Post("/Admin/Users", "/Admin/Users/Toggle/" + user.Id);
        Assert.Equal(SubscriptionStatus.Inactive, (await app.Package(package)).Status);
        await Post("/", "/Account/Logout");
        var response = await Login(user.Email!, "matkhau123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // ở lại trang đăng nhập kèm báo lỗi
        Assert.Contains("bị khoá", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task User_sends_a_card_from_the_personalize_page()
    {
        var user = await app.NewUser();
        await Login(user.Email!, "matkhau123");
        app.Mail.Sent.Clear();
        (string, string)[] Form(string to) => [("Message", "Chúc vui"), ("To", to), ("Subject", "Thiệp"), ("YoutubeUrl", "")];
        Assert.Equal(HttpStatusCode.OK, (await Post("/Card/Personalize/1", null, Form("a@x.com, sai"))).StatusCode);
        Assert.Empty(app.Mail.Sent);
        Assert.Equal("/Template/1", (await Post("/Card/Personalize/1", null, Form("a@x.com, b@x.com"))).Headers.Location!.ToString());
        Assert.Equal(2, app.Mail.Sent.Count);
        Assert.Equal(user.Email, app.Mail.Sent[0].ReplyTo.Mailboxes.Single().Address);
    }

    [Fact]
    public async Task User_subscribes_by_transfer_then_pays_next_month()
    {
        var user = await app.NewUser();
        await Login(user.Email!, "matkhau123");
        (string, string)[] form = [("Emails", AppFixture.Emails(10)), ("Mode", "Auto"), ("SendTime", "08:00"), ("TransferCode", "FT12345")];
        Assert.Equal("/Subscribe/My", (await Post("/Subscribe", null, form)).Headers.Location!.ToString());
        var id = await app.Run<AppDbContext, int>(db => db.Subscriptions.Where(s => s.UserId == user.Id).Select(s => s.SubscriptionId).SingleAsync());
        Assert.Equal("FT12345", (await app.Package(id)).Payments.Single().TransferCode);

        Assert.DoesNotContain("Thanh toán kỳ tiếp theo", WebUtility.HtmlDecode(await http.GetStringAsync("/Subscribe/My"))); // còn khoản chờ duyệt
        var payment = (await app.Package(id)).Payments.Single().PaymentId;
        Assert.Null(await app.Run<PaymentService, string?>(s => s.ApproveAsync(payment, user.Id)));
        await Post("/Subscribe/My", "/Subscribe/Pay", ("TransferCode", "FT67890"));
        Assert.Equal(new DateOnly(2027, 1, 1), (await app.Package(id)).Payments.Single(p => p.TransferCode == "FT67890").PeriodStart);
        Assert.Equal(SubscriptionStatus.Active, (await app.Package(id)).Status);
        Assert.Contains("Đang hoạt động", WebUtility.HtmlDecode(await http.GetStringAsync("/Subscribe/My")));
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/Subscribe/Edit")).StatusCode);
    }

    [Fact]
    public async Task Used_template_cannot_be_deleted_but_unused_can()
    {
        var (used, unused) = await app.Run<AppDbContext, (int, int)>(async db =>
        {
            var category = await db.Categories.FirstAsync();
            var a = new Template { CategoryId = category.CategoryId, Title = "Đã dùng", ImagePath = "/img/templates/sinh-nhat-1.jpg" };
            var b = new Template { CategoryId = category.CategoryId, Title = "Chưa dùng", ImagePath = "/img/templates/sinh-nhat-1.jpg" };
            db.AddRange(a, b, new Card { Template = a, SenderId = (await db.Users.FirstAsync()).Id, Message = "x" });
            await db.SaveChangesAsync();
            return (a.TemplateId, b.TemplateId);
        });
        await LoginAdmin();
        await Post("/Admin/Templates", "/Admin/Templates/Delete/" + used);
        await Post("/Admin/Templates", "/Admin/Templates/Delete/" + unused);
        var left = await app.Run<AppDbContext, List<int>>(db => db.Templates.Where(t => t.TemplateId == used || t.TemplateId == unused).Select(t => t.TemplateId).ToListAsync());
        // Dọn để không ảnh hưởng test đếm 24 mẫu
        await app.Run<AppDbContext, int>(async db => { await db.Cards.Where(c => c.TemplateId == used).ExecuteDeleteAsync(); return await db.Templates.Where(t => t.TemplateId == used).ExecuteDeleteAsync(); });
        Assert.Equal([used], left);
    }

    [Fact]
    public async Task Form_without_antiforgery_token_is_refused() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync("/Feedback", new FormUrlEncodedContent([new("FullName", "x")]))).StatusCode);

    [Fact]
    public async Task Sepay_webhook_needs_api_key_and_answers_success()
    {
        var id = await app.NewPackage(await app.NewUser());
        Assert.Null(await app.Run<EGreetings.Web.Services.PaymentService, string?>(s => s.OpenTransferAsync(id)));
        var code = (await app.Package(id)).Payments.Single().PayCode;
        // Đúng mẫu dữ liệu SePay gửi, lấy từ tài liệu của SePay
        var json = $$"""
            {"id":{{Random.Shared.NextInt64(1, long.MaxValue)}},"gateway":"MBBank","transactionDate":"2026-12-03 09:01:00","accountNumber":"0123456789",
             "subAccount":"","code":null,"content":"{{code}} chuyen tien","transferType":"in","description":"","transferAmount":50000,
             "accumulated":0,"referenceCode":"FT26337001"}
            """;
        HttpRequestMessage Request(string? key)
        {
            var r = new HttpRequestMessage(HttpMethod.Post, "/sepay/webhook") { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
            if (key is not null) r.Headers.TryAddWithoutValidation("Authorization", "Apikey " + key);
            return r;
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.SendAsync(Request(null))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.SendAsync(Request("wrong-key"))).StatusCode);
        Assert.Equal(SubscriptionStatus.Pending, (await app.Package(id)).Status);
        var ok = await http.SendAsync(Request("sepay-test-key"));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("""{"success":true}""", await ok.Content.ReadAsStringAsync());
        Assert.Equal(SubscriptionStatus.Active, (await app.Package(id)).Status);
    }

    /// <summary>Kho ảnh hỏng, giống khi Cloudflare R2 từ chối kết nối.</summary>
    private sealed class BrokenStorage : EGreetings.Web.Services.IFileStorage
    {
        public Task<string> SaveAsync(Stream content, string folder, string extension) =>
            throw new EGreetings.Web.Services.StorageException("R2 từ chối kết nối", new HttpRequestException("TLS handshake failure"));
        public Task<byte[]?> ReadAsync(string key) => Task.FromResult<byte[]?>(null);
        public Task DeleteAsync(string key) => Task.CompletedTask;
        public string Url(string key) => key;
    }

    [Fact]
    public async Task Card_with_photo_shows_an_error_instead_of_crashing_when_storage_is_down()
    {
        await using var broken = app.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.AddSingleton<EGreetings.Web.Services.IFileStorage, BrokenStorage>()));
        var client = broken.CreateClient(new() { AllowAutoRedirect = false });
        async Task<string> TokenOf(string page) => Token().Match(await client.GetStringAsync(page)).Groups[1].Value;

        var user = await app.NewUser();
        await client.PostAsync("/Account/Login", new FormUrlEncodedContent([new("Email", user.Email!), new("Password", "matkhau123"),
            new("__RequestVerificationToken", await TokenOf("/Account/Login"))]));
        app.Mail.Sent.Clear();
        var before = await app.Run<AppDbContext, int>(db => db.Cards.CountAsync());

        var form = new MultipartFormDataContent
        {
            { new StringContent("Chúc vui"), "Message" }, { new StringContent("a@x.com"), "To" }, { new StringContent("Thiệp"), "Subject" },
            { new StringContent(""), "YoutubeUrl" }, { new StringContent(await TokenOf("/Card/Personalize/1")), "__RequestVerificationToken" },
            { new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1]), "Photo", "anh.png" }
        };
        var response = await client.PostAsync("/Card/Personalize/1", form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // ở lại form kèm báo lỗi, không phải trang lỗi 500
        Assert.Contains("Chưa lưu được ảnh", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        Assert.Empty(app.Mail.Sent);
        Assert.Equal(before, await app.Run<AppDbContext, int>(db => db.Cards.CountAsync()));
    }
}
