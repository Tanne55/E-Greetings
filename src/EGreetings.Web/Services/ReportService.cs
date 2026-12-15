using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Services;

public record DayRow(DateOnly Day, int Sent, int Failed, int Manual, int Subscription);
public record DailyReport(DateOnly From, DateOnly To, List<DayRow> Days, List<(string Name, int Count)> Categories,
    decimal Revenue);

/// <summary>UC18: báo cáo theo khoảng ngày, tính theo giờ Việt Nam.</summary>
public class ReportService(AppDbContext db)
{
    public async Task<DailyReport> BuildAsync(DateOnly from, DateOnly to)
    {
        // Đổi khoảng ngày Việt Nam sang UTC để lọc trên chỉ mục SentAt
        var start = VnClock.StartOfDayUtc(from);
        var end = VnClock.StartOfDayUtc(to.AddDays(1));
        var sends = db.CardTransactions.Where(t => t.SentAt >= start && t.SentAt < end);

        // Cộng 7 giờ trước khi lấy ngày, nếu không thiệp gửi lúc 00:30 sẽ bị tính cho hôm trước
        var days = await sends.GroupBy(t => t.SentAt.AddHours(VnClock.Offset).Date).Select(g => new
        {
            Day = g.Key,
            Sent = g.Count(t => t.Status == SendStatus.Sent),
            Failed = g.Count(t => t.Status == SendStatus.Failed),
            Manual = g.Count(t => t.Card.SubscriptionId == null),
            Auto = g.Count(t => t.Card.SubscriptionId != null)
        }).OrderByDescending(g => g.Day).ToListAsync();

        var categories = await sends.GroupBy(t => t.Card.Template.Category.Name)
            .Select(g => new { g.Key, Count = g.Count() }).OrderByDescending(g => g.Count).ToListAsync();

        var revenue = await db.Payments
            .Where(p => p.Status == PaymentStatus.Approved && p.ReviewedAt >= start && p.ReviewedAt < end)
            .SumAsync(p => p.Amount);

        return new(from, to,
            days.Select(d => new DayRow(DateOnly.FromDateTime(d.Day), d.Sent, d.Failed, d.Manual, d.Auto)).ToList(),
            categories.Select(c => (c.Key, c.Count)).ToList(),
            revenue);
    }
}
