using System.Text;
using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using EGreetings.Web.Infrastructure;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Areas.Admin.Controllers;

public record Dashboard(int Users, int SentToday, int PendingPayments, int UnreadFeedbacks, List<Payment> Latest);

/// <summary>SC11 Tổng quan.</summary>
public class HomeController(AppDbContext db, VnClock clock) : AdminController
{
    /// <summary>Bốn con số trong ngày và 5 khoản chờ duyệt mới nhất. “Hôm nay” tính theo giờ Việt Nam.</summary>
    public async Task<IActionResult> Index()
    {
        var today = VnClock.StartOfDayUtc(clock.Today);
        var pending = db.Payments.Where(p => p.Status == PaymentStatus.Pending);
        return View(new Dashboard(
            await db.Users.CountAsync(),
            await db.CardTransactions.CountAsync(t => t.SentAt >= today && t.Status == SendStatus.Sent),
            await pending.CountAsync(),
            await db.Feedbacks.CountAsync(f => !f.IsRead),
            await pending.Include(p => p.Subscription.User).OrderByDescending(p => p.PaymentId).Take(5).ToListAsync()));
    }
}

/// <summary>SC15 Giao dịch gửi thiệp.</summary>
public class TransactionsController(AppDbContext db) : AdminController
{
    /// <summary>UC14: lọc theo ngày, trạng thái, nguồn gửi và email. Ô nào để trống thì bỏ qua điều kiện đó.</summary>
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, SendStatus? status, string? source, string? q, int page = 1)
    {
        var query = db.CardTransactions.Include(t => t.Card.Sender).Include(t => t.Card.Template).AsQueryable();
        if (from is { } f) { var start = VnClock.StartOfDayUtc(VnClock.Limit(f)); query = query.Where(t => t.SentAt >= start); }
        if (to is { } e) { var end = VnClock.StartOfDayUtc(VnClock.Limit(e).AddDays(1)); query = query.Where(t => t.SentAt < end); }
        if (status is not null) query = query.Where(t => t.Status == status);
        if (source == "manual") query = query.Where(t => t.Card.SubscriptionId == null);
        if (source == "auto") query = query.Where(t => t.Card.SubscriptionId != null);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(t => t.RecipientEmail.Contains(q.Trim()) || t.Card.Sender.Email!.Contains(q.Trim()));
        return View(await PagedList<CardTransaction>.CreateAsync(query.OrderByDescending(t => t.TransactionId), page));
    }
}

/// <summary>SC16 Thanh toán.</summary>
public class PaymentsController(AppDbContext db, PaymentService payments) : AdminController
{
    /// <summary>Hai tab: khoản chờ duyệt và khoản đã xử lý.</summary>
    public async Task<IActionResult> Index(bool done = false, int page = 1)
    {
        var query = db.Payments.Include(p => p.Subscription.User).Include(p => p.ReviewedBy)
            .Where(p => done ? p.Status != PaymentStatus.Pending : p.Status == PaymentStatus.Pending);
        return View(await PagedList<Payment>.CreateAsync(query.OrderByDescending(p => p.PaymentId), page));
    }

    /// <summary>UC15: duyệt. Lỗi nghiệp vụ, như khoản đã có người xử lý, hiện thành thông báo.</summary>
    [HttpPost]
    public async Task<IActionResult> Approve(int id)
    {
        Report(await payments.ApproveAsync(id, UserId), "Đã duyệt thanh toán.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>UC15: từ chối, bắt buộc có lý do.</summary>
    [HttpPost]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        Report(Reason.Check(reason) ?? await payments.RejectAsync(id, UserId, reason!.Trim()), "Đã từ chối thanh toán.");
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>SC17 Gói Subscribe.</summary>
public class SubscriptionsController(AppDbContext db, SubscriptionService subscriptions) : AdminController
{
    /// <summary>Danh sách gói, lọc theo trạng thái và tìm theo tên hoặc email chủ gói.</summary>
    public async Task<IActionResult> Index(SubscriptionStatus? status, string? q, int page = 1)
    {
        var query = db.Subscriptions.Include(s => s.User).Include(s => s.Recipients).AsQueryable();
        if (status is not null) query = query.Where(s => s.Status == status);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(s => s.User.FullName.Contains(q.Trim()) || s.User.Email!.Contains(q.Trim()));
        return View(await PagedList<Subscription>.CreateAsync(query.OrderByDescending(s => s.SubscriptionId), page));
    }

    /// <summary>UC16: bật hoặc tắt gói bằng tay, lý do được lưu để người dùng đọc được.</summary>
    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, bool active, string? reason)
    {
        Report(Reason.Check(reason) ?? await subscriptions.SetStatusAsync(id, active, reason!.Trim()), active ? "Đã bật gói." : "Đã tắt gói.");
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>SC18 Người dùng.</summary>
public class UsersController(AppDbContext db, UserManager<AppUser> users) : AdminController
{
    /// <summary>UC17: danh sách người dùng. Đánh dấu ai là Admin để ẩn nút khoá.</summary>
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var query = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(u => u.FullName.Contains(q.Trim()) || u.Email!.Contains(q.Trim()));
        ViewBag.Admins = (await users.GetUsersInRoleAsync(DbSeeder.AdminRole)).Select(u => u.Id).ToHashSet();
        return View(await PagedList<AppUser>.CreateAsync(query.OrderByDescending(u => u.CreatedAt), page));
    }

    /// <summary>Khoá hoặc mở khoá. Khoá thì tắt luôn gói và đăng xuất người đó ở mọi nơi.</summary>
    [HttpPost]
    public async Task<IActionResult> Toggle(string id)
    {
        if (await users.FindByIdAsync(id) is not { } user) return NotFound();
        if (await users.IsInRoleAsync(user, DbSeeder.AdminRole)) Error("Không khoá được tài khoản Admin.");
        else
        {
            user.IsActive = !user.IsActive;
            await users.UpdateSecurityStampAsync(user);
            if (!user.IsActive)
                await db.Subscriptions.Where(s => s.UserId == id && s.Status != SubscriptionStatus.Inactive)
                    .ExecuteUpdateAsync(u => u.SetProperty(s => s.Status, SubscriptionStatus.Inactive).SetProperty(s => s.StatusNote, "Tài khoản bị khoá."));
            Success(user.IsActive ? "Đã mở khoá tài khoản." : "Đã khoá tài khoản.");
        }
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>SC19 Báo cáo theo ngày.</summary>
public class ReportsController(ReportService reports, VnClock clock) : AdminController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to) => View(await BuildAsync(from, to));

    /// <summary>Xuất bảng theo ngày. Dấu BOM ở đầu file giúp Excel đọc đúng tiếng Việt.</summary>
    public async Task<IActionResult> Csv(DateOnly? from, DateOnly? to)
    {
        var report = await BuildAsync(from, to);
        var text = new StringBuilder("Ngày,Thành công,Lỗi,Thủ công,Subscription\r\n");
        foreach (var d in report.Days) text.Append($"{d.Day:yyyy-MM-dd},{d.Sent},{d.Failed},{d.Manual},{d.Subscription}\r\n");
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text.ToString())).ToArray(), "text/csv",
            $"bao-cao-{report.From:yyyyMMdd}-{report.To:yyyyMMdd}.csv");
    }

    private Task<DailyReport> BuildAsync(DateOnly? from, DateOnly? to)
    {
        // Mặc định 7 ngày gần nhất; nhập ngược thì đổi chỗ
        var end = VnClock.Limit(to ?? clock.Today);
        var start = VnClock.Limit(from ?? end.AddDays(-6));
        return start <= end ? reports.BuildAsync(start, end) : reports.BuildAsync(end, start);
    }
}

/// <summary>Lý do là bắt buộc khi từ chối thanh toán và khi bật hoặc tắt gói.</summary>
public static class Reason
{
    /// <summary>Trả về câu báo lỗi, hoặc null khi lý do hợp lệ.</summary>
    public static string? Check(string? reason) =>
        string.IsNullOrWhiteSpace(reason) ? "Vui lòng nhập lý do." : reason.Trim().Length > 300 ? "Lý do tối đa 300 ký tự." : null;
}
