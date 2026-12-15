using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Services;

/// <summary>UC19: gửi thiệp hằng ngày cho các gói đang hoạt động.</summary>
public class DailyCardRunner(AppDbContext db, VnClock clock, SubscriptionService subscriptions, CardService cards,
    ILogger<DailyCardRunner> log)
{
    /// <summary>Tắt gói hết hạn rồi gửi cho mọi gói đã tới giờ. Trả về số gói đã gửi.</summary>
    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        await subscriptions.ExpireOverdueAsync();
        var today = clock.Today;
        var time = TimeOnly.FromDateTime(clock.Now);
        var due = await db.Subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active && s.EndDate >= today && s.SendTime <= time
                        && (s.LastSentDate == null || s.LastSentDate < today))
            .Select(s => s.SubscriptionId).ToListAsync(ct);

        var count = 0;
        foreach (var id in due)
        {
            ct.ThrowIfCancellationRequested();
            try { if (await SendAsync(id, today, ct)) count++; }
            // Một gói lỗi không được chặn các gói sau
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Gói {Id} gửi thiệp hằng ngày thất bại", id); }
            db.ChangeTracker.Clear();
        }
        return count;
    }

    private async Task<bool> SendAsync(int id, DateOnly today, CancellationToken ct)
    {
        var sub = await db.Subscriptions.Include(s => s.User).Include(s => s.Recipients).FirstAsync(s => s.SubscriptionId == id, ct);
        var template = await PickAsync(sub, today, ct);
        if (template is null) return false;

        // Ghi ngày gửi TRƯỚC khi gửi. Nếu ứng dụng tắt giữa chừng thì lần chạy sau bỏ qua gói này,
        // nên không ai nhận thiệp thứ hai trong ngày.
        var claimed = await db.Subscriptions
            .Where(s => s.SubscriptionId == id && (s.LastSentDate == null || s.LastSentDate < today))
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.LastSentDate, today).SetProperty(s => s.NextTemplateIndex, sub.NextTemplateIndex), ct);
        if (claimed == 0) return false;

        var card = new Card
        {
            Template = template, Sender = sub.User, SubscriptionId = id,
            Message = sub.Message ?? template.DefaultMessage ?? template.Title
        };
        await cards.SendAsync(card, sub.Recipients.Select(r => r.Email), $"{sub.User.FullName} gửi bạn thiệp “{template.Title}”", ct);
        return true;
    }

    /// <summary>Chọn mẫu theo chế độ của gói.</summary>
    private async Task<Template?> PickAsync(Subscription sub, DateOnly today, CancellationToken ct)
    {
        if (sub.Mode == SubscriptionMode.Selected)
        {
            // Lấy mẫu kế tiếp, bỏ qua mẫu Admin đã ẩn, hết danh sách thì quay lại đầu
            var chosen = await db.Set<SubscriptionTemplate>()
                .Where(t => t.SubscriptionId == sub.SubscriptionId && t.Template.IsActive && t.Template.Category.IsActive)
                .OrderBy(t => t.SortOrder).Select(t => t.Template).ToListAsync(ct);
            if (chosen.Count > 0)
            {
                var index = sub.NextTemplateIndex % chosen.Count;
                sub.NextTemplateIndex = index + 1;
                return chosen[index];
            }
        }
        // Tự động: ưu tiên danh mục có dịp trong 7 ngày tới, không có thì lấy ngẫu nhiên trong mọi mẫu
        var all = await db.Templates.Visible().Include(t => t.Category).ToListAsync(ct);
        var near = all.Where(t => OccasionPicker.IsNear(t.Category.EventDay, t.Category.EventMonth, today)).ToList();
        var pool = near.Count > 0 ? near : all;
        return pool.Count == 0 ? null : pool[Random.Shared.Next(pool.Count)];
    }
}

/// <summary>Bộ lập lịch chạy cùng ứng dụng, gọi DailyCardRunner mỗi 15 phút.</summary>
public class DailyCardJob(IServiceScopeFactory scopes, ILogger<DailyCardJob> log) : BackgroundService
{
    /// <summary>Chạy ngay khi khởi động rồi lặp lại theo chu kỳ. Một lượt bị lỗi chỉ ghi log, lượt sau vẫn chạy.</summary>
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var count = await scope.ServiceProvider.GetRequiredService<DailyCardRunner>().RunAsync(ct);
                if (count > 0) log.LogInformation("Đã gửi thiệp hằng ngày cho {Count} gói", count);
            }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Lượt gửi thiệp hằng ngày bị lỗi"); }
        } while (await timer.WaitForNextTickAsync(ct));
    }
}
