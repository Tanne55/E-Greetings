using System.Security.Claims;
using EGreetings.Web.Data;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EGreetings.Tests;

[Collection("app")]
public class DatabaseTests(AppFixture app)
{
    /// <summary>Chạy lần hai không được tạo thêm dữ liệu.</summary>
    [Fact]
    public async Task Seeder_creates_6_categories_24_templates_1_admin_and_is_idempotent()
    {
        await app.Run<DbSeeder, int>(async s => { await s.SeedAsync(); return 0; });
        var (categories, templates, admins) = await app.Run<AppDbContext, (int, int, int)>(async db =>
            (await db.Categories.CountAsync(), await db.Templates.CountAsync(), await db.Users.CountAsync(u => u.Email == "admin@test.com")));
        Assert.Equal((6, 24, 1), (categories, templates, admins));
    }

    /// <summary>Thiếu file ảnh thì trang chủ và email đều hỏng hình.</summary>
    [Fact]
    public async Task Every_seeded_template_has_an_image_file()
    {
        var paths = await app.Run<AppDbContext, List<string>>(db => db.Templates.Select(t => t.ImagePath).ToListAsync());
        foreach (var path in paths.Where(p => p.StartsWith("/img/")))
            Assert.True(await app.Run<IFileStorage, byte[]?>(s => s.ReadAsync(path)) is { Length: > 0 }, path);
    }

    /// <summary>Chỉ mục duy nhất trong CSDL là lớp chặn cuối khi hai yêu cầu tới cùng lúc.</summary>
    [Fact]
    public async Task Second_open_subscription_for_one_user_is_rejected()
    {
        var user = await app.NewUser();
        await app.NewPackage(user);
        await Assert.ThrowsAsync<DbUpdateException>(() => app.Run<AppDbContext, int>(db =>
        {
            db.Subscriptions.Add(new Subscription { UserId = user.Id });
            return db.SaveChangesAsync();
        }));
    }
}

[Collection("app")]
public class AccountServiceTests(AppFixture app)
{
    private static ExternalLoginInfo Google(string email, string key) => new(
        new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.Email, email), new(ClaimTypes.Name, "Trần Google")])), "Google", key, "Google");

    /// <summary>Lần đầu đăng nhập Google: tạo tài khoản đã xác nhận email, vai trò User.</summary>
    [Fact]
    public async Task Google_creates_user_with_User_role()
    {
        var email = $"g{Guid.NewGuid():N}@gmail.com";
        var isUser = await app.Run<IServiceProvider, bool>(async sp =>
        {
            var user = await sp.GetRequiredService<ExternalLoginService>().FindOrCreateAsync(Google(email, email));
            return await sp.GetRequiredService<UserManager<AppUser>>().IsInRoleAsync(user!, DbSeeder.UserRole) && user!.FullName == "Trần Google";
        });
        Assert.True(isUser);
    }

    /// <summary>Người khác có thể đã đăng ký hộ email này bằng mật khẩu của họ; chủ thật vào thì mật khẩu đó phải mất.</summary>
    [Fact]
    public async Task Google_link_to_unconfirmed_account_removes_old_password()
    {
        var old = await app.NewUser();
        var hasPassword = await app.Run<IServiceProvider, bool>(async sp =>
        {
            var user = await sp.GetRequiredService<ExternalLoginService>().FindOrCreateAsync(Google(old.Email!, old.Id));
            Assert.Equal(old.Id, user!.Id);
            return await sp.GetRequiredService<UserManager<AppUser>>().HasPasswordAsync(user);
        });
        Assert.False(hasPassword);
    }

    /// <summary>Đúng quy định FR-05: ít nhất 8 ký tự, có chữ và số.</summary>
    [Theory]
    [InlineData("abc123", false)]
    [InlineData("abcdefgh", false)]
    [InlineData("12345678", false)]
    [InlineData("abcd1234", true)]
    public async Task Password_needs_8_chars_letter_and_digit(string password, bool ok)
    {
        var result = await app.Run<UserManager<AppUser>, IdentityResult>(u =>
            u.CreateAsync(new AppUser { UserName = $"{Guid.NewGuid():N}@x.com", Email = $"{Guid.NewGuid():N}@x.com" }, password));
        Assert.Equal(ok, result.Succeeded);
    }
}

[Collection("app")]
public class CardTests(AppFixture app)
{
    /// <summary>Gửi một thiệp bằng dịch vụ thật với hộp thư giả.</summary>
    private async Task<(int Sent, int Failed, int CardId)> Send(string message, params string[] to)
    {
        var user = await app.NewUser();
        return await app.Run<IServiceProvider, (int, int, int)>(async sp =>
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var card = new Card { Template = await db.Templates.FirstAsync(), Sender = await db.Users.SingleAsync(u => u.Id == user.Id), Message = message, YoutubeUrl = "https://youtu.be/dQw4w9WgXcQ" };
            var (sent, failed) = await sp.GetRequiredService<CardService>().SendAsync(card, to, "Chúc mừng");
            return (sent, failed, card.CardId);
        });
    }

    /// <summary>Địa chỉ lỗi được ghi là Lỗi, các địa chỉ sau vẫn nhận được thiệp.</summary>
    [Fact]
    public async Task One_failed_address_does_not_stop_the_others()
    {
        var (sent, failed, id) = await Send("Xin chào", "a@x.com", "fail@x.com", "b@x.com");
        Assert.Equal((2, 1), (sent, failed));
        var rows = await app.Run<AppDbContext, List<CardTransaction>>(db => db.CardTransactions.Where(t => t.CardId == id).ToListAsync());
        Assert.Equal(3, rows.Count);
        Assert.Equal("Hộp thư không tồn tại", rows.Single(r => r.Status == SendStatus.Failed).ErrorMessage);
    }

    /// <summary>Kho ảnh không đọc được, giống khi R2 mất kết nối lúc đang gửi.</summary>
    private sealed class UnreadableStorage : IFileStorage
    {
        public Task<string> SaveAsync(Stream content, string folder, string extension) => throw new NotSupportedException();
        public Task<byte[]?> ReadAsync(string key) => throw new HttpRequestException("R2 mất kết nối");
        public Task DeleteAsync(string key) => Task.CompletedTask;
        public string Url(string key) => key;
    }

    /// <summary>Không đọc được ảnh thì mọi người nhận được ghi là Lỗi, không để mất dấu lượt gửi.</summary>
    [Fact]
    public async Task Unreadable_image_records_every_recipient_as_failed()
    {
        var user = await app.NewUser();
        app.Mail.Sent.Clear();
        var (result, rows) = await app.Run<IServiceProvider, ((int, int), List<CardTransaction>)>(async sp =>
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var service = new CardService(db, app.Mail, new CardEmail(new UnreadableStorage()), sp.GetRequiredService<ILogger<CardService>>());
            var card = new Card { Template = await db.Templates.FirstAsync(), Sender = await db.Users.SingleAsync(u => u.Id == user.Id), Message = "x" };
            var r = await service.SendAsync(card, ["a@x.com", "b@x.com"], "Chúc mừng");
            return (r, await db.CardTransactions.Where(t => t.CardId == card.CardId).ToListAsync());
        });
        Assert.Equal((0, 2), result);
        Assert.Equal(2, rows.Count(r => r.Status == SendStatus.Failed));
        Assert.Empty(app.Mail.Sent);
    }

    /// <summary>Lời nhắn chứa thẻ HTML phải hiện thành chữ, không chạy được mã trong email.</summary>
    [Fact]
    public async Task Message_is_html_encoded_and_template_image_is_embedded()
    {
        app.Mail.Sent.Clear();
        await Send("<script>alert(1)</script>\nDòng hai", "a@x.com");
        var mail = Assert.Single(app.Mail.Sent);
        Assert.DoesNotContain("<script>", mail.HtmlBody);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;<br>", mail.HtmlBody);
        Assert.Contains("youtube.com/watch?v=dQw4w9WgXcQ", mail.HtmlBody);
        var image = Assert.Single(mail.BodyParts, p => p.ContentType.IsMimeType("image", "*"));
        Assert.Contains("cid:" + image.ContentId, mail.HtmlBody);
        Assert.Single(mail.To);
    }
}

[Collection("app")]
public class PaymentTests
{
    private readonly AppFixture app;

    public PaymentTests(AppFixture fixture)
    {
        app = fixture;
        app.Time.VnNow = new(2026, 12, 3, 9, 0, 0);
    }

    /// <summary>Người dùng khai báo đã chuyển khoản.</summary>
    private Task<string?> Transfer(int id) => app.Run<PaymentService, string?>(s => s.DeclareTransferAsync(id, "FT123"));
    /// <summary>Admin duyệt khoản đang chờ của gói.</summary>
    private async Task<string?> Approve(int id)
    {
        var payment = (await app.Package(id)).Payments.Single(p => p.Status == PaymentStatus.Pending).PaymentId;
        var admin = await app.Run<AppDbContext, string>(db => db.Users.Where(u => u.Email == "admin@test.com").Select(u => u.Id).SingleAsync());
        return await app.Run<PaymentService, string?>(s => s.ApproveAsync(payment, admin));
    }

    [Fact]
    public async Task Paying_again_moves_to_next_month_and_then_stops()
    {
        var id = await app.NewPackage(await app.NewUser());
        await app.PayBySepay(id);
        await app.PayBySepay(id);
        Assert.Equal(new DateOnly(2027, 1, 31), (await app.Package(id)).EndDate);
        Assert.NotNull(await Transfer(id)); // đã trả trước tới hết tháng sau
    }

    /// <summary>Không cho khai báo chồng khi khoản trước chưa được duyệt.</summary>
    [Fact]
    public async Task Second_transfer_is_refused_while_one_is_pending()
    {
        var id = await app.NewPackage(await app.NewUser());
        Assert.Null(await Transfer(id));
        Assert.NotNull(await Transfer(id));
        Assert.Single((await app.Package(id)).Payments);
    }

    /// <summary>Trả giữa tháng vẫn chỉ dùng tới ngày cuối tháng đó.</summary>
    [Fact]
    public async Task Approved_transfer_activates_until_end_of_month()
    {
        var id = await app.NewPackage(await app.NewUser());
        await Transfer(id);
        Assert.Null(await Approve(id));
        var sub = await app.Package(id);
        Assert.Equal((SubscriptionStatus.Active, new DateOnly(2026, 12, 31)), (sub.Status, sub.EndDate!.Value));
    }

    /// <summary>Duyệt khoản của tháng đã qua thì ghi nhận tiền nhưng không bật gói.</summary>
    [Fact]
    public async Task Late_approval_of_past_month_does_not_activate()
    {
        var id = await app.NewPackage(await app.NewUser());
        await Transfer(id);
        app.Time.VnNow = new(2027, 1, 2, 9, 0, 0);
        Assert.Null(await Approve(id));
        Assert.Equal(SubscriptionStatus.Pending, (await app.Package(id)).Status);
    }

    /// <summary>Duyệt bị từ chối thì khoản vẫn phải ở trạng thái chờ, không lưu nửa chừng.</summary>
    [Fact]
    public async Task Approval_is_refused_when_user_has_another_open_package()
    {
        var user = await app.NewUser();
        var first = await app.NewPackage(user);
        await Transfer(first);
        await app.Run<SubscriptionService, string?>(s => s.SetStatusAsync(first, false, "tắt"));
        var second = await app.NewPackage(user);
        Assert.NotEqual(first, second);
        Assert.NotNull(await Approve(first));
        Assert.Equal(PaymentStatus.Pending, (await app.Package(first)).Payments.Single().Status);
    }

    /// <summary>Tạo khoản chờ và trả về mã thanh toán của nó.</summary>
    private async Task<string> OpenTransfer(int id)
    {
        Assert.Null(await app.Run<PaymentService, string?>(s => s.OpenTransferAsync(id)));
        return (await app.Package(id)).Payments.Single(p => p.Status == PaymentStatus.Pending).PayCode!;
    }

    /// <summary>Mã giao dịch SePay chưa từng dùng.</summary>
    private static long NewTxn() => Random.Shared.NextInt64(1, long.MaxValue);

    /// <summary>Giả lập SePay báo một giao dịch vào tài khoản.</summary>
    private Task<SepayOutcome> Sepay(long txn, string content, decimal amount = 50_000, string type = "in") =>
        app.Run<PaymentService, SepayOutcome>(s => s.RecordSepayAsync(new SepayTransfer(txn, "MBBank", null, null, null, content, type, amount, "FT" + txn)));

    [Fact]
    public async Task Sepay_transfer_with_payment_code_activates_package()
    {
        var id = await app.NewPackage(await app.NewUser());
        var code = await OpenTransfer(id);
        Assert.Matches("^EG[A-Z0-9]{8}$", code);
        var txn = NewTxn();
        // Ngân hàng thường chèn thêm chữ và có thể đổi chữ hoa thành chữ thường
        Assert.Equal(SepayOutcome.Approved, await Sepay(txn, $"NGUYEN VAN A chuyen tien {code.ToLowerInvariant()} FT26337"));
        var sub = await app.Package(id);
        var payment = sub.Payments.Single();
        Assert.Equal((PaymentStatus.Approved, "FT" + txn, (long?)txn), (payment.Status, payment.TransferCode, payment.SepayId));
        Assert.Equal((SubscriptionStatus.Active, new DateOnly(2026, 12, 31)), (sub.Status, sub.EndDate!.Value));
    }

    /// <summary>SePay gửi lại khi chưa nhận được trả lời, kể cả nhiều lần cùng lúc.</summary>
    [Fact]
    public async Task Same_sepay_transaction_reported_three_times_is_recorded_once()
    {
        var id = await app.NewPackage(await app.NewUser());
        var code = await OpenTransfer(id);
        var txn = NewTxn();
        var results = await Task.WhenAll(Sepay(txn, code), Sepay(txn, code), Sepay(txn, code));
        Assert.Single(results, r => r == SepayOutcome.Approved);
        var sub = await app.Package(id);
        Assert.Single(sub.Payments);
        Assert.Equal(new DateOnly(2026, 12, 31), sub.EndDate);
    }

    /// <summary>Thiếu tiền, tiền ra và mã lạ đều không được bật gói.</summary>
    [Fact]
    public async Task Underpaid_outgoing_or_unknown_transfer_changes_nothing()
    {
        var id = await app.NewPackage(await app.NewUser());
        var code = await OpenTransfer(id);
        Assert.Equal(SepayOutcome.Underpaid, await Sepay(NewTxn(), code, 49_000));
        Assert.Equal(SepayOutcome.Ignored, await Sepay(NewTxn(), code, type: "out"));
        Assert.Equal(SepayOutcome.Unmatched, await Sepay(NewTxn(), "EGZZZZZZZZ chuyen tien"));
        var sub = await app.Package(id);
        Assert.Equal((PaymentStatus.Pending, SubscriptionStatus.Pending), (sub.Payments.Single().Status, sub.Status));
    }

    /// <summary>Tiền tới sau khi sang tháng thì tính cho tháng mới, người dùng không mất tiền.</summary>
    [Fact]
    public async Task Transfer_arriving_next_month_pays_the_new_month()
    {
        app.Time.VnNow = new(2026, 12, 30, 9, 0, 0);
        var id = await app.NewPackage(await app.NewUser());
        var code = await OpenTransfer(id);
        app.Time.VnNow = new(2027, 1, 2, 9, 0, 0);
        Assert.Equal(SepayOutcome.Approved, await Sepay(NewTxn(), code));
        var sub = await app.Package(id);
        Assert.Equal(new DateOnly(2027, 1, 1), sub.Payments.Single().PeriodStart);
        Assert.Equal((SubscriptionStatus.Active, new DateOnly(2027, 1, 31)), (sub.Status, sub.EndDate!.Value));
    }

    [Fact]
    public async Task Money_for_a_rejected_transfer_moves_to_next_month_when_this_month_is_paid()
    {
        var id = await app.NewPackage(await app.NewUser());
        var late = await OpenTransfer(id);
        var payment = (await app.Package(id)).Payments.Single().PaymentId;
        var admin = await app.Run<AppDbContext, string>(db => db.Users.Where(u => u.Email == "admin@test.com").Select(u => u.Id).SingleAsync());
        Assert.Null(await app.Run<PaymentService, string?>(s => s.RejectAsync(payment, admin, "Chưa thấy tiền")));
        await app.PayBySepay(id);
        // Tiền của khoản bị từ chối tới sau khi tháng này đã trả xong
        Assert.Equal(SepayOutcome.Approved, await Sepay(NewTxn(), late));
        var sub = await app.Package(id);
        Assert.Equal(2, sub.Payments.Count(p => p.Status == PaymentStatus.Approved));
        Assert.Equal(new DateOnly(2027, 1, 31), sub.EndDate);
    }

    /// <summary>Đề bài yêu cầu tối thiểu 10 email; sửa gói thì thay toàn bộ danh sách cũ.</summary>
    [Fact]
    public async Task Nine_recipients_are_refused_and_editing_replaces_the_list()
    {
        var user = await app.NewUser();
        Task<(int Id, string Field, string? Error)> Save(string emails) => app.Run<SubscriptionService, (int, string, string?)>(s =>
            s.SaveAsync(user.Id, new PackageInput(emails, SubscriptionMode.Auto, [], null, new TimeOnly(8, 0))));
        Assert.Equal("Emails", (await Save(AppFixture.Emails(9))).Field);
        var first = await Save(AppFixture.Emails(10));
        var second = await Save(AppFixture.Emails(12));
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(12, (await app.Package(first.Id)).Recipients.Count);
    }
}

[Collection("app")]
public class DailyCardTests(AppFixture app)
{
    /// <summary>Chạy một lượt của bộ lập lịch, không phải chờ 15 phút.</summary>
    private Task<int> RunJob() => app.Run<DailyCardRunner, int>(r => r.RunAsync());

    /// <summary>Gói đã trả tiền, sẵn sàng để bộ lập lịch gửi.</summary>
    private async Task<int> ActivePackage(SubscriptionMode mode = SubscriptionMode.Auto, params int[] templates)
    {
        var id = await app.NewPackage(await app.NewUser(), mode, templates);
        await app.PayBySepay(id);
        return id;
    }

    /// <summary>Các thiệp bộ lập lịch đã tạo cho gói.</summary>
    private Task<List<Card>> Cards(int id) => app.Run<AppDbContext, List<Card>>(db =>
        db.Cards.Include(c => c.Transactions).Where(c => c.SubscriptionId == id).OrderBy(c => c.CardId).ToListAsync());

    /// <summary>Chưa tới giờ thì chưa gửi; chạy lại trong ngày không gửi lần hai.</summary>
    [Fact]
    public async Task Waits_until_send_time_then_sends_once_per_day()
    {
        app.Time.VnNow = new(2026, 12, 10, 7, 59, 0);
        var id = await ActivePackage();
        await RunJob();
        Assert.Empty(await Cards(id));
        app.Time.VnNow = new(2026, 12, 10, 8, 1, 0);
        await RunJob();
        await RunJob();
        Assert.Equal(10, Assert.Single(await Cards(id)).Transactions.Count);
    }

    /// <summary>Lần lượt theo danh sách, bỏ qua mẫu đã ẩn rồi quay lại đầu.</summary>
    [Fact]
    public async Task Selected_mode_rotates_and_skips_hidden_templates()
    {
        app.Time.VnNow = new(2026, 12, 11, 9, 0, 0);
        var ids = await app.Run<AppDbContext, List<int>>(db => db.Templates.OrderByDescending(t => t.TemplateId).Take(3).Select(t => t.TemplateId).ToListAsync());
        var id = await ActivePackage(SubscriptionMode.Selected, [.. ids]);
        Task Hide(bool active) => app.Run<AppDbContext, int>(db => db.Templates.Where(t => t.TemplateId == ids[1])
            .ExecuteUpdateAsync(u => u.SetProperty(t => t.IsActive, active)));
        await Hide(false);
        for (var day = 11; day <= 13; day++)
        {
            app.Time.VnNow = new(2026, 12, day, 9, 0, 0);
            await RunJob();
        }
        await Hide(true);
        Assert.Equal([ids[0], ids[2], ids[0]], (await Cards(id)).Select(c => c.TemplateId));
    }

    /// <summary>Gần Giáng sinh thì phải chọn mẫu Giáng sinh.</summary>
    [Fact]
    public async Task Auto_mode_prefers_the_coming_occasion()
    {
        app.Time.VnNow = new(2026, 12, 20, 9, 0, 0);
        var id = await ActivePackage();
        await RunJob();
        var template = Assert.Single(await Cards(id)).TemplateId;
        Assert.Equal("giang-sinh", await app.Run<AppDbContext, string>(db => db.Templates.Where(t => t.TemplateId == template).Select(t => t.Category.Slug).SingleAsync()));
    }

    /// <summary>Không còn mẫu nào hiện thì chưa tính là đã gửi, để Admin bật lại mẫu là gửi được trong ngày.</summary>
    [Fact]
    public async Task No_visible_template_skips_package_without_claiming()
    {
        app.Time.VnNow = new(2026, 12, 11, 7, 0, 0);
        var id = await ActivePackage();
        app.Time.VnNow = new(2026, 12, 11, 8, 1, 0);
        Task Show(bool active) => app.Run<AppDbContext, int>(db => db.Categories.ExecuteUpdateAsync(u => u.SetProperty(c => c.IsActive, active)));
        await Show(false);
        try { Assert.Equal(0, await RunJob()); }
        finally { await Show(true); }
        Assert.Null((await app.Package(id)).LastSentDate);
        await RunJob();
        Assert.Single(await Cards(id));
    }

    /// <summary>Hết ngày cuối kỳ thì gói tự tắt và không gửi nữa.</summary>
    [Fact]
    public async Task Expired_package_is_deactivated_and_not_sent()
    {
        app.Time.VnNow = new(2026, 12, 3, 9, 0, 0);
        var id = await ActivePackage();
        app.Time.VnNow = new(2027, 1, 1, 9, 0, 0);
        await RunJob();
        Assert.Empty(await Cards(id));
        Assert.Equal(SubscriptionStatus.Inactive, (await app.Package(id)).Status);
    }

    [Fact]
    public async Task Package_claimed_before_crash_is_not_sent_again()
    {
        app.Time.VnNow = new(2026, 12, 14, 9, 0, 0);
        var id = await ActivePackage();
        // Giả lập: lần chạy trước đã ghi ngày gửi rồi ứng dụng tắt
        await app.Run<AppDbContext, int>(db => db.Subscriptions.Where(s => s.SubscriptionId == id)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.LastSentDate, new DateOnly(2026, 12, 14))));
        await RunJob();
        Assert.Empty(await Cards(id));
    }
}

[Collection("app")]
public class ReportTests(AppFixture app)
{
    [Fact]
    public async Task Report_groups_by_Vietnam_day()
    {
        var user = await app.NewUser();
        await app.Run<AppDbContext, int>(async db =>
        {
            db.Cards.Add(new Card
            {
                TemplateId = await db.Templates.Select(t => t.TemplateId).FirstAsync(), SenderId = user.Id, Message = "x",
                // 17:30 UTC ngày 1 là 00:30 ngày 2 ở Việt Nam
                Transactions = [new() { RecipientEmail = "a@x.com", Subject = "x", SentAt = new(2020, 5, 1, 17, 30, 0) },
                                new() { RecipientEmail = "b@x.com", Subject = "x", SentAt = new(2020, 5, 1, 16, 30, 0), Status = SendStatus.Failed }]
            });
            return await db.SaveChangesAsync();
        });
        var report = await app.Run<ReportService, DailyReport>(r => r.BuildAsync(new(2020, 5, 2), new(2020, 5, 2)));
        Assert.Equal(new DayRow(new(2020, 5, 2), 1, 0, 1, 0), Assert.Single(report.Days));
        report = await app.Run<ReportService, DailyReport>(r => r.BuildAsync(new(2020, 5, 1), new(2020, 5, 2)));
        Assert.Equal(2, report.Days.Count);
        Assert.Equal(2, Assert.Single(report.Categories).Count);
    }
}

public class ImageUploadTests
{
    /// <summary>Đóng gói mảng byte thành file tải lên để kiểm tra.</summary>
    private static Task<(string? Extension, string? Error)> Check(string name, byte[] bytes) =>
        ImageUpload.CheckAsync(new FormFile(new MemoryStream(bytes), 0, bytes.Length, "f", name));

    [Fact]
    public async Task Only_real_images_up_to_2MB_are_accepted()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1], jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0];
        Assert.Equal(".png", (await Check("a.PNG", png)).Extension);
        Assert.Equal(".jpg", (await Check("a.jpeg", jpg)).Extension);
        Assert.NotNull((await Check("a.png", "<html><script>"u8.ToArray())).Error);   // file khác đổi tên thành .png
        Assert.NotNull((await Check("a.html", png)).Error);
        Assert.NotNull((await Check("a.png", [])).Error);
        Assert.Null((await Check("a.jpg", [.. jpg, .. new byte[ImageUpload.MaxBytes - jpg.Length]])).Error);
        Assert.NotNull((await Check("a.jpg", [.. jpg, .. new byte[ImageUpload.MaxBytes - jpg.Length + 1]])).Error);
    }
}
