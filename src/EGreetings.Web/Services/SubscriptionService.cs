using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Services;

/// <summary>Nội dung gói người dùng nhập trên form.</summary>
public record PackageInput(string? Emails, SubscriptionMode Mode, IReadOnlyList<int> TemplateIds, string? Message, TimeOnly SendTime);

/// <summary>Tạo, sửa, bật, tắt gói Subscribe.</summary>
public class SubscriptionService(AppDbContext db, VnClock clock)
{
    public const int MinRecipients = 10;

    /// <summary>Gói đang chờ duyệt hoặc đang hoạt động của một người, nếu có.</summary>
    public Task<Subscription?> FindOpenAsync(string userId) =>
        db.Subscriptions.FirstOrDefaultAsync(s => s.UserId == userId && s.Status != SubscriptionStatus.Inactive);

    /// <summary>
    /// Lưu gói: sửa gói đang mở nếu có, ngược lại tạo gói mới ở trạng thái Chờ duyệt.
    /// Khi dữ liệu sai thì Error có nội dung và Field cho biết ô bị lỗi.
    /// </summary>
    public async Task<(int Id, string Field, string? Error)> SaveAsync(string userId, PackageInput input)
    {
        var emails = EmailList.Parse(input.Emails);
        if (emails.Invalid.Count > 0) return (0, "Emails", "Email sai định dạng: " + string.Join(", ", emails.Invalid));
        if (emails.Duplicates.Count > 0) return (0, "Emails", "Email bị trùng: " + string.Join(", ", emails.Duplicates));
        if (emails.Valid.Count < MinRecipients)
            return (0, "Emails", $"Cần tối thiểu {MinRecipients} email, bạn mới nhập {emails.Valid.Count}.");
        // Chừa khoảng trống cuối ngày vì bộ lập lịch kiểm tra mỗi 15 phút, gửi 23:50 có thể lỡ sang hôm sau
        if (input.SendTime < new TimeOnly(5, 0) || input.SendTime > new TimeOnly(22, 0))
            return (0, "SendTime", "Giờ gửi trong khoảng 05:00 đến 22:00.");

        var templateIds = input.Mode == SubscriptionMode.Auto ? [] : await db.Templates.Visible()
            .Where(t => input.TemplateIds.Contains(t.TemplateId)).Select(t => t.TemplateId).ToListAsync();
        if (input.Mode == SubscriptionMode.Selected && templateIds.Count == 0)
            return (0, "TemplateIds", "Chọn ít nhất 1 mẫu thiệp.");

        await using var tx = await db.Database.BeginTransactionAsync();
        var sub = await FindOpenAsync(userId);
        if (sub is null) db.Subscriptions.Add(sub = new Subscription { UserId = userId, Status = SubscriptionStatus.Pending });
        else
        {
            // Danh sách con được thay toàn bộ
            await db.Set<SubscriptionRecipient>().Where(r => r.SubscriptionId == sub.SubscriptionId).ExecuteDeleteAsync();
            await db.Set<SubscriptionTemplate>().Where(t => t.SubscriptionId == sub.SubscriptionId).ExecuteDeleteAsync();
        }
        sub.Mode = input.Mode;
        sub.Message = string.IsNullOrWhiteSpace(input.Message) ? null : input.Message.Trim();
        sub.SendTime = input.SendTime;
        sub.Recipients = emails.Valid.Select(e => new SubscriptionRecipient { Email = e }).ToList();
        // Giữ đúng thứ tự người dùng đã chọn
        sub.Templates = input.TemplateIds.Distinct().Where(templateIds.Contains)
            .Select((id, i) => new SubscriptionTemplate { TemplateId = id, SortOrder = i }).ToList();
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (sub.SubscriptionId, "", null);
    }

    /// <summary>
    /// Admin bật hoặc tắt gói bằng tay. Khi bật mà kỳ đã trả hết hạn thì cho dùng tới cuối tháng này.
    /// Trả về thông báo lỗi, hoặc null nếu xong.
    /// </summary>
    public async Task<string?> SetStatusAsync(int id, bool active, string note)
    {
        var sub = await db.Subscriptions.Include(s => s.User).FirstOrDefaultAsync(s => s.SubscriptionId == id);
        if (sub is null) return "Không tìm thấy gói.";
        if (active && !sub.User.IsActive) return "Tài khoản của chủ gói đang bị khoá.";
        if (active && await HasOtherOpenAsync(sub)) return "Người dùng đã có gói khác đang mở.";
        if (active) Activate(sub, BillingPeriod.Of(clock.Today).End);
        else sub.Status = SubscriptionStatus.Inactive;
        sub.StatusNote = note;
        await db.SaveChangesAsync();
        return null;
    }

    /// <summary>Mỗi người chỉ được có một gói đang mở, nên phải kiểm tra trước khi bật một gói cũ.</summary>
    public Task<bool> HasOtherOpenAsync(Subscription sub) => db.Subscriptions.AnyAsync(s =>
        s.UserId == sub.UserId && s.SubscriptionId != sub.SubscriptionId && s.Status != SubscriptionStatus.Inactive);

    /// <summary>Bật gói tới một ngày. Không rút ngắn hạn nếu gói đã trả xa hơn.</summary>
    public void Activate(Subscription sub, DateOnly until)
    {
        sub.Status = SubscriptionStatus.Active;
        sub.StatusNote = null;
        sub.StartDate ??= clock.Today;
        if (sub.EndDate is null || sub.EndDate < until) sub.EndDate = until;
    }

    /// <summary>UC20: tắt mọi gói có ngày hết hạn trước hôm nay.</summary>
    public Task<int> ExpireOverdueAsync()
    {
        var today = clock.Today;
        return db.Subscriptions.Where(s => s.Status == SubscriptionStatus.Active && s.EndDate < today)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.Status, SubscriptionStatus.Inactive)
                .SetProperty(s => s.StatusNote, "Hết kỳ đã trả mà chưa có thanh toán tháng sau."));
    }
}
