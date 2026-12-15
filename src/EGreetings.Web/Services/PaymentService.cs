using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EGreetings.Web.Services;

/// <summary>
/// Thanh toán theo tháng bằng chuyển khoản: SePay tự xác nhận khi tiền vào, hoặc Admin duyệt tay.
/// </summary>
public class PaymentService(AppDbContext db, SubscriptionService subscriptions, VnClock clock, IOptions<PlanOptions> plan)
{
    /// <summary>Kỳ cần trả tiếp theo: tháng đầu tiên chưa có thanh toán được duyệt. null = đã trả trước đủ.</summary>
    public async Task<BillingPeriod?> NextPeriodAsync(int subscriptionId) =>
        BillingPeriod.FirstUnpaid(clock.Today, await ApprovedStartsAsync(subscriptionId));

    /// <summary>UC10: người dùng khai báo đã chuyển khoản. Trả về thông báo lỗi, hoặc null nếu xong.</summary>
    public async Task<string?> DeclareTransferAsync(int subscriptionId, string transferCode, string? payCode = null)
    {
        if (await db.Payments.AnyAsync(p => p.SubscriptionId == subscriptionId && p.Status == PaymentStatus.Pending))
            return "Bạn đang có một khoản chờ duyệt.";
        if (await NextPeriodAsync(subscriptionId) is not { } period) return "Bạn đã trả trước tới hết tháng sau.";
        db.Payments.Add(new Payment
        {
            SubscriptionId = subscriptionId, PeriodStart = period.Start, PeriodEnd = period.End,
            Amount = plan.Value.MonthlyFee, TransferCode = transferCode.Trim(), PayCode = payCode
        });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            // Bấm nút hai lần liền nhau: chỉ mục duy nhất trong CSDL giữ lại một khai báo
            return "Bạn đang có một khoản chờ duyệt.";
        }
        return null;
    }

    /// <summary>
    /// Chuyển khoản qua SePay: tạo khoản chờ kèm mã thanh toán để người dùng ghi vào nội dung chuyển khoản.
    /// Trả về thông báo lỗi, hoặc null nếu xong.
    /// </summary>
    public async Task<string?> OpenTransferAsync(int subscriptionId)
    {
        var code = SepayCode.New();
        return await DeclareTransferAsync(subscriptionId, code, code);
    }

    /// <summary>
    /// SePay báo có tiền vào. Tìm khoản có mã trong nội dung chuyển khoản rồi duyệt như Admin duyệt.
    /// Tiền đã vào thì luôn ghi vào tháng đầu tiên chưa trả, kể cả khi khoản này bị huỷ trước đó
    /// (Admin từ chối vì chưa thấy tiền) hoặc khi tiền tới trễ sang tháng sau.
    /// </summary>
    public async Task<SepayOutcome> RecordSepayAsync(SepayTransfer t)
    {
        if (!string.Equals(t.TransferType, "in", StringComparison.OrdinalIgnoreCase)) return SepayOutcome.Ignored;
        // Một tài khoản SePay có thể liên kết nhiều tài khoản ngân hàng: chỉ nhận tiền vào đúng tài khoản của gói
        if (plan.Value.AccountNumber != "" && !string.IsNullOrEmpty(t.AccountNumber) && t.AccountNumber != plan.Value.AccountNumber)
            return SepayOutcome.Ignored;
        if (await db.Payments.AnyAsync(p => p.SepayId == t.Id)) return SepayOutcome.Duplicate;
        var codes = SepayCode.Find(t);
        var payment = await db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.PayCode != null && codes.Contains(p.PayCode));
        if (payment is null) return SepayOutcome.Unmatched;
        if (payment.Status == PaymentStatus.Approved) return SepayOutcome.Duplicate;
        if (t.TransferAmount < payment.Amount) return SepayOutcome.Underpaid;

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var period = BillingPeriod.FirstUnpaid(clock.Today, await ApprovedStartsAsync(payment.SubscriptionId), 120)!;
            var now = clock.UtcNow;
            // Chỉ đổi khi khoản chưa được duyệt, nên SePay báo nhiều lần cùng lúc cũng chỉ một lần thắng
            var changed = await db.Payments.Where(p => p.PaymentId == payment.PaymentId && p.Status != PaymentStatus.Approved)
                .ExecuteUpdateAsync(u => u.SetProperty(p => p.Status, PaymentStatus.Approved).SetProperty(p => p.SepayId, t.Id)
                    .SetProperty(p => p.PeriodStart, period.Start).SetProperty(p => p.PeriodEnd, period.End)
                    .SetProperty(p => p.Amount, t.TransferAmount).SetProperty(p => p.ReviewedAt, now)
                    .SetProperty(p => p.RejectReason, (string?)null)
                    .SetProperty(p => p.TransferCode, string.IsNullOrEmpty(t.ReferenceCode) ? $"SePay {t.Id}" : t.ReferenceCode));
            if (changed == 0)
            {
                await tx.RollbackAsync();
                return SepayOutcome.Duplicate;
            }
            var sub = await db.Subscriptions.Include(s => s.User).FirstAsync(s => s.SubscriptionId == payment.SubscriptionId);
            if (sub.User.IsActive && !await subscriptions.HasOtherOpenAsync(sub)) subscriptions.Activate(sub, period.End);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return SepayOutcome.Approved;
        }
        catch (DbUpdateException)
        {
            // Lần báo khác vừa ghi xong trước một nhịp (trùng SepayId). Nếu không phải vậy thì đây là lỗi thật, ném lại.
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            if (await db.Payments.AnyAsync(p => p.SepayId == t.Id || (p.PaymentId == payment.PaymentId && p.Status == PaymentStatus.Approved)))
                return SepayOutcome.Duplicate;
            throw;
        }
    }

    /// <summary>UC15: Admin duyệt chuyển khoản và bật gói tới hết kỳ đã trả.</summary>
    public async Task<string?> ApproveAsync(int paymentId, string adminId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // Chỉ đổi khi khoản vẫn đang chờ, nên hai Admin bấm cùng lúc cũng chỉ duyệt một lần
        var now = clock.UtcNow;
        var changed = await db.Payments.Where(p => p.PaymentId == paymentId && p.Status == PaymentStatus.Pending)
            .ExecuteUpdateAsync(u => u.SetProperty(p => p.Status, PaymentStatus.Approved)
                .SetProperty(p => p.ReviewedById, adminId).SetProperty(p => p.ReviewedAt, now));
        if (changed == 0) return "Khoản này đã được xử lý trước đó.";

        var payment = await db.Payments.Include(p => p.Subscription).ThenInclude(s => s.User).FirstAsync(p => p.PaymentId == paymentId);
        if (payment.PeriodEnd >= clock.Today)
        {
            if (!payment.Subscription.User.IsActive) return "Tài khoản của chủ gói đang bị khoá.";
            if (await subscriptions.HasOtherOpenAsync(payment.Subscription)) return "Người dùng đã có gói khác đang mở.";
            subscriptions.Activate(payment.Subscription, payment.PeriodEnd);
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return null;
    }

    /// <summary>UC15: Admin từ chối khoản đang chờ, kèm lý do để người dùng đọc được.</summary>
    public async Task<string?> RejectAsync(int paymentId, string adminId, string reason)
    {
        var now = clock.UtcNow;
        var changed = await db.Payments.Where(p => p.PaymentId == paymentId && p.Status == PaymentStatus.Pending)
            .ExecuteUpdateAsync(u => u.SetProperty(p => p.Status, PaymentStatus.Rejected).SetProperty(p => p.RejectReason, reason)
                .SetProperty(p => p.ReviewedById, adminId).SetProperty(p => p.ReviewedAt, now));
        return changed == 0 ? "Khoản này đã được xử lý trước đó." : null;
    }

    /// <summary>Ngày đầu của các tháng đã trả, dùng để tìm tháng đầu tiên chưa trả.</summary>
    private Task<List<DateOnly>> ApprovedStartsAsync(int subscriptionId) => db.Payments
        .Where(p => p.SubscriptionId == subscriptionId && p.Status == PaymentStatus.Approved).Select(p => p.PeriodStart).ToListAsync();
}
