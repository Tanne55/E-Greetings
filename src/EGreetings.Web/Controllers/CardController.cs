using System.Security.Claims;
using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using EGreetings.Web.Infrastructure;
using EGreetings.Web.Models;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Controllers;

/// <summary>UC05, UC06: cá nhân hoá và gửi thiệp (SC06, SC07).</summary>
[Authorize]
public class CardController(AppDbContext db, CardService cards, IFileStorage storage, ILogger<CardController> log) : AppController
{
    private const int MaxRecipients = 10;

    /// <summary>UC05: mở form cá nhân hoá, điền sẵn lời chúc của mẫu và tiêu đề có tên người gửi.</summary>
    public async Task<IActionResult> Personalize(int id)
    {
        if (await FindAsync(id) is not { } template) return NotFound();
        ViewBag.Template = template;
        return View(new CardForm
        {
            Message = template.DefaultMessage ?? "",
            Subject = $"{User.FindFirstValue(AppSignInManager.FullNameClaim)} gửi bạn một tấm thiệp"
        });
    }

    [HttpPost, EnableRateLimiting("forms")]
    public async Task<IActionResult> Personalize(int id, CardForm form)
    {
        if (await FindAsync(id) is not { } template) return NotFound();

        var to = EmailList.Parse(form.To);
        if (to.Invalid.Count > 0) ModelState.AddModelError(nameof(form.To), "Email sai định dạng: " + string.Join(", ", to.Invalid));
        else if (to.Valid.Count == 0 && form.To?.Length > 0) ModelState.AddModelError(nameof(form.To), "Nhập ít nhất một email người nhận.");
        else if (to.Valid.Count > MaxRecipients) ModelState.AddModelError(nameof(form.To), $"Tối đa {MaxRecipients} người nhận mỗi lần.");
        if (form.YoutubeUrl is not null && YouTubeLink.GetVideoId(form.YoutubeUrl) is null)
            ModelState.AddModelError(nameof(form.YoutubeUrl), "Link YouTube không hợp lệ.");
        string? extension = null;
        if (form.Photo is not null)
        {
            (extension, var error) = await ImageUpload.CheckAsync(form.Photo);
            if (error is not null) ModelState.AddModelError(nameof(form.Photo), error);
        }
        if (!ModelState.IsValid)
        {
            ViewBag.Template = template;
            return View(form);
        }

        var card = new Card
        {
            Template = template, Sender = await db.Users.FirstAsync(u => u.Id == UserId), Message = form.Message.Trim(),
            YoutubeUrl = form.YoutubeUrl?.Trim()
        };
        if (form.Photo is not null)
        {
            await using var stream = form.Photo.OpenReadStream();
            try { card.PhotoPath = await storage.SaveAsync(stream, "cards", extension!); }
            catch (StorageException e)
            {
                // Kho ảnh lỗi thì chưa gửi gì, giữ nguyên form để người dùng thử lại hoặc bỏ ảnh
                log.LogError(e, "Không lưu được ảnh thiệp");
                ModelState.AddModelError(nameof(form.Photo), "Chưa lưu được ảnh. Hãy thử lại sau, hoặc gửi thiệp không kèm ảnh.");
                ViewBag.Template = template;
                return View(form);
            }
        }
        var (sent, failed) = await cards.SendAsync(card, to.Valid, form.Subject.Trim());
        if (failed == 0) Success($"Đã gửi thiệp tới {sent} người nhận.");
        // Không ai nhận được thì nhiều khả năng email hoặc kho ảnh đang lỗi, không chỉ do địa chỉ
        else if (sent == 0) Error("Chưa gửi được thiệp cho ai. Hãy kiểm tra địa chỉ email, hoặc thử lại sau vì hệ thống gửi có thể đang lỗi.");
        else Error($"Gửi được {sent} người, thất bại {failed} người. Hãy kiểm tra lại địa chỉ email.");
        return RedirectToAction("Template", "Catalog", new { id });
    }

    private Task<Template?> FindAsync(int id) => db.Templates.Visible().FirstOrDefaultAsync(t => t.TemplateId == id);
}
