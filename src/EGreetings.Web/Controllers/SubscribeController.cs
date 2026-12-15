using EGreetings.Web.Data;
using EGreetings.Web.Infrastructure;
using EGreetings.Web.Models;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EGreetings.Web.Controllers;

/// <summary>UC08–UC10: đăng ký gói, quản lý gói, trả tiền (SC09, SC10).</summary>
[Authorize]
public class SubscribeController(AppDbContext db, SubscriptionService subscriptions, PaymentService payments,
    IOptions<SepayOptions> sepay, IOptions<PlanOptions> plan) : AppController
{
    /// <summary>Chuyển khoản qua mã QR, SePay tự xác nhận; tắt thì người dùng tự nhập mã giao dịch và Admin duyệt.</summary>
    private bool AutoTransfer => SepayCode.AutoConfirm(sepay.Value, plan.Value);

    public async Task<IActionResult> Index()
    {
        var latest = await LatestAsync();
        // Đang có gói, hoặc gói cũ còn khoản chờ duyệt: không đăng ký chồng thêm
        if (latest is not null && (latest.Status != SubscriptionStatus.Inactive || latest.Payments.Any(p => p.Status == PaymentStatus.Pending)))
            return RedirectToAction(nameof(My));
        return await FormAsync(ToForm(latest), isNew: true);
    }

    /// <summary>UC08: lưu gói rồi mở khoản thanh toán đầu tiên. Có SePay thì hiện mã QR, không thì ghi mã giao dịch người dùng nhập.</summary>
    [HttpPost]
    public async Task<IActionResult> Index(PackageForm form)
    {
        if (!AutoTransfer && string.IsNullOrWhiteSpace(form.TransferCode))
            ModelState.AddModelError(nameof(form.TransferCode), "Nhập mã giao dịch chuyển khoản.");
        if (!ModelState.IsValid || await SaveAsync(form) is not { } id) return await FormAsync(form, isNew: true);

        if (AutoTransfer)
        {
            Report(await payments.OpenTransferAsync(id), "Đã đăng ký. Quét mã QR để chuyển khoản, gói tự bật khi tiền vào.");
            return RedirectToAction(nameof(My));
        }
        Report(await payments.DeclareTransferAsync(id, form.TransferCode!), "Đã đăng ký. Gói sẽ hoạt động sau khi Admin xác nhận thanh toán.");
        return RedirectToAction(nameof(My));
    }

    /// <summary>UC09: trang Gói của tôi. Chưa từng có gói thì chuyển sang form đăng ký.</summary>
    public async Task<IActionResult> My()
    {
        if (await LatestAsync() is not { } sub) return RedirectToAction(nameof(Index));
        ViewBag.NextPeriod = await payments.NextPeriodAsync(sub.SubscriptionId);
        return View(sub);
    }

    /// <summary>Chỉ sửa được gói đang mở; gói đã tắt thì phải đăng ký lại.</summary>
    public async Task<IActionResult> Edit() =>
        await LatestAsync() is { } sub && sub.Status != SubscriptionStatus.Inactive ? await FormAsync(ToForm(sub), isNew: false) : RedirectToAction(nameof(Index));

    /// <summary>Lưu thay đổi của gói đang mở. Không đụng tới thanh toán.</summary>
    [HttpPost]
    public async Task<IActionResult> Edit(PackageForm form)
    {
        if (await subscriptions.FindOpenAsync(UserId) is null) return RedirectToAction(nameof(Index));
        if (!ModelState.IsValid || await SaveAsync(form) is null) return await FormAsync(form, isNew: false);
        Success("Đã lưu gói.");
        return RedirectToAction(nameof(My));
    }

    /// <summary>Trả kỳ tiếp theo bằng chuyển khoản.</summary>
    [HttpPost]
    public async Task<IActionResult> Pay(string? transferCode)
    {
        if (await subscriptions.FindOpenAsync(UserId) is not { } sub) return RedirectToAction(nameof(Index));
        if (AutoTransfer)
        {
            Report(await payments.OpenTransferAsync(sub.SubscriptionId), "Quét mã QR để chuyển khoản, gói tự bật khi tiền vào.");
            return RedirectToAction(nameof(My));
        }
        // Dùng lại đúng luật của ô mã giao dịch trên form đăng ký
        var valid = transferCode is not null && System.Text.RegularExpressions.Regex.IsMatch(transferCode, @"^[A-Za-z0-9._\-]{4,50}$");
        Report(valid ? await payments.DeclareTransferAsync(sub.SubscriptionId, transferCode!) : "Mã giao dịch gồm 4–50 chữ và số, không dấu.",
            "Đã ghi nhận. Admin sẽ kiểm tra và duyệt.");
        return RedirectToAction(nameof(My));
    }

    /// <summary>Trang Gói của tôi hỏi định kỳ để tự tải lại khi SePay đã xác nhận tiền vào.</summary>
    public async Task<IActionResult> PaymentState() =>
        Json(new { pending = await db.Payments.AnyAsync(p => p.Subscription.UserId == UserId && p.Status == PaymentStatus.Pending) });

    /// <summary>Lưu gói; nếu sai thì gắn lỗi vào đúng ô và trả về null.</summary>
    private async Task<int?> SaveAsync(PackageForm form)
    {
        var (id, field, error) = await subscriptions.SaveAsync(UserId, new(form.Emails, form.Mode, form.TemplateIds, form.Message, form.SendTime));
        if (error is null) return id;
        ModelState.AddModelError(field, error);
        return null;
    }

    /// <summary>Form đăng ký và form sửa dùng chung một trang, khác nhau ở IsNew.</summary>
    private async Task<IActionResult> FormAsync(PackageForm form, bool isNew)
    {
        ViewBag.IsNew = isNew;
        ViewBag.Templates = await db.Templates.Visible().Include(t => t.Category).OrderBy(t => t.Category.DisplayOrder).ThenBy(t => t.TemplateId).ToListAsync();
        return View("Index", form);
    }

    private Task<Subscription?> LatestAsync() => db.Subscriptions.Where(s => s.UserId == UserId)
        // Gói đang mở đứng trước gói đã tắt
        .OrderBy(s => s.Status == SubscriptionStatus.Inactive).ThenByDescending(s => s.SubscriptionId)
        .Include(s => s.Recipients).Include(s => s.Payments).Include(s => s.Templates).ThenInclude(t => t.Template)
        .AsSplitQuery().FirstOrDefaultAsync();

    private static PackageForm ToForm(Subscription? sub) => sub is null ? new() : new()
    {
        Emails = string.Join("\n", sub.Recipients.Select(r => r.Email)), Mode = sub.Mode, Message = sub.Message, SendTime = sub.SendTime,
        TemplateIds = sub.Templates.OrderBy(t => t.SortOrder).Select(t => t.TemplateId).ToList()
    };
}

/// <summary>
/// SePay gọi vào đây khi tài khoản ngân hàng có giao dịch. Khoá API trong header Authorization thay cho mã chống giả mạo của form.
/// SePay chỉ coi là thành công khi nhận HTTP 200 kèm {"success": true}, nên mọi giao dịch đã đọc được đều trả về như vậy,
/// kể cả giao dịch không liên quan, để SePay không gửi lại.
/// </summary>
[ApiController, IgnoreAntiforgeryToken]
public class SepayWebhookController(IOptions<SepayOptions> options, PaymentService payments, ILogger<SepayWebhookController> log) : ControllerBase
{
    private static readonly System.Text.Json.JsonSerializerOptions Json = new(System.Text.Json.JsonSerializerDefaults.Web);

    [HttpPost("/sepay/webhook")]
    public async Task<IActionResult> Post()
    {
        if (string.IsNullOrEmpty(options.Value.ApiKey)) return NotFound();
        // Kiểm tra khoá trước khi đọc dữ liệu
        if (!SepayCode.KeyMatches(Request.Headers.Authorization.ToString(), options.Value.ApiKey)) return Unauthorized();
        SepayTransfer? transfer;
        try { transfer = await System.Text.Json.JsonSerializer.DeserializeAsync<SepayTransfer>(Request.Body, Json); }
        catch (System.Text.Json.JsonException) { return BadRequest(); }
        if (transfer is null) return BadRequest();

        var outcome = await payments.RecordSepayAsync(transfer);
        // Thiếu tiền hoặc không khớp mã thì Admin cần biết để đối chiếu với sao kê
        if (outcome is SepayOutcome.Underpaid or SepayOutcome.Unmatched)
            log.LogWarning("SePay {Id}: {Outcome}, {Amount} đ, nội dung \"{Content}\"", transfer.Id, outcome, transfer.TransferAmount, transfer.Content);
        else log.LogInformation("SePay {Id}: {Outcome}", transfer.Id, outcome);
        return Ok(new { success = true });
    }
}
