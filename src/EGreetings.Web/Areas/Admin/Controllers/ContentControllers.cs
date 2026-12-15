using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using EGreetings.Web.Infrastructure;
using EGreetings.Web.Models;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Areas.Admin.Controllers;

/// <summary>SC12 Danh mục.</summary>
public class CategoriesController(AppDbContext db) : AdminController
{
    /// <summary>Danh mục theo thứ tự hiển thị, kèm số mẫu của từng danh mục.</summary>
    public async Task<IActionResult> Index() =>
        View(await db.Categories.OrderBy(c => c.DisplayOrder).Select(c => new CategoryRow(c, c.Templates.Count)).ToListAsync());

    /// <summary>UC11: id = 0 là thêm mới, ngược lại mở danh mục để sửa.</summary>
    public async Task<IActionResult> Edit(int id = 0)
    {
        if (id == 0) return View(new CategoryForm());
        var c = await db.Categories.FindAsync(id);
        return c is null ? NotFound() : View(new CategoryForm
        {
            CategoryId = id, Name = c.Name, Description = c.Description, EventDay = c.EventDay, EventMonth = c.EventMonth,
            DisplayOrder = c.DisplayOrder, IsActive = c.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(CategoryForm form)
    {
        var slug = Slug.From(form.Name ?? "");
        if ((form.EventDay is null) != (form.EventMonth is null))
            ModelState.AddModelError(nameof(form.EventDay), "Nhập cả ngày và tháng, hoặc để trống cả hai.");
        if (form.Name is not null && slug == "") ModelState.AddModelError(nameof(form.Name), "Tên phải có chữ hoặc số.");
        else if (await db.Categories.AnyAsync(c => c.CategoryId != form.CategoryId && (c.Name == form.Name || c.Slug == slug)))
            ModelState.AddModelError(nameof(form.Name), "Tên danh mục đã có.");
        if (!ModelState.IsValid) return View(form);

        var category = form.CategoryId == 0 ? db.Categories.Add(new Category()).Entity : await db.Categories.FindAsync(form.CategoryId);
        if (category is null) return NotFound();
        category.Name = form.Name!.Trim();
        // Đường dẫn chỉ đặt một lần, để liên kết cũ không hỏng khi đổi tên
        if (category.CategoryId == 0) category.Slug = slug;
        category.Description = form.Description;
        category.EventDay = form.EventDay;
        category.EventMonth = form.EventMonth;
        category.DisplayOrder = form.DisplayOrder;
        category.IsActive = form.IsActive;
        await db.SaveChangesAsync();
        Success("Đã lưu danh mục.");
        return RedirectToAction(nameof(Index));
    }
}

public record CategoryRow(Category Category, int TemplateCount);

/// <summary>SC13 Mẫu thiệp.</summary>
public class TemplatesController(AppDbContext db, IFileStorage storage, ILogger<TemplatesController> log) : AdminController
{
    /// <summary>Danh sách mẫu, kể cả mẫu đang ẩn, lọc theo danh mục và tiêu đề.</summary>
    public async Task<IActionResult> Index(int? categoryId, string? q, int page = 1)
    {
        var query = db.Templates.Include(t => t.Category).AsQueryable();
        if (categoryId is not null) query = query.Where(t => t.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(t => t.Title.Contains(q.Trim()));
        ViewBag.Categories = await CategoriesAsync(categoryId);
        return View(await PagedList<Template>.CreateAsync(query.OrderByDescending(t => t.TemplateId), page));
    }

    /// <summary>UC12: id = 0 là thêm mới, ngược lại mở mẫu để sửa.</summary>
    public async Task<IActionResult> Edit(int id = 0)
    {
        ViewBag.Categories = await CategoriesAsync(null);
        if (id == 0) return View(new TemplateForm());
        var t = await db.Templates.FindAsync(id);
        return t is null ? NotFound() : View(new TemplateForm
        {
            TemplateId = id, CategoryId = t.CategoryId, Title = t.Title, DefaultMessage = t.DefaultMessage, ImagePath = t.ImagePath, IsActive = t.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(TemplateForm form)
    {
        var template = form.TemplateId == 0 ? new Template { CreatedById = UserId } : await db.Templates.FindAsync(form.TemplateId);
        if (template is null) return NotFound();

        // Thêm mới bắt buộc có ảnh; sửa thì có thể giữ ảnh cũ
        string? extension = null, error = null;
        if (form.Image is not null) (extension, error) = await ImageUpload.CheckAsync(form.Image);
        else if (form.TemplateId == 0) error = "Chọn ảnh cho mẫu thiệp.";
        if (error is not null) ModelState.AddModelError(nameof(form.Image), error);
        if (!ModelState.IsValid)
        {
            form.ImagePath = template.ImagePath;
            ViewBag.Categories = await CategoriesAsync(null);
            return View(form);
        }

        var oldImage = template.ImagePath;
        if (form.Image is not null)
        {
            await using var stream = form.Image.OpenReadStream();
            try { template.ImagePath = await storage.SaveAsync(stream, "templates", extension!); }
            catch (StorageException e)
            {
                log.LogError(e, "Không lưu được ảnh mẫu thiệp");
                ModelState.AddModelError(nameof(form.Image), "Chưa lưu được ảnh lên kho lưu trữ. Hãy kiểm tra cấu hình R2 rồi thử lại.");
                form.ImagePath = oldImage;
                ViewBag.Categories = await CategoriesAsync(null);
                return View(form);
            }
        }
        template.CategoryId = form.CategoryId;
        template.Title = form.Title.Trim();
        template.DefaultMessage = form.DefaultMessage;
        template.IsActive = form.IsActive;
        if (template.TemplateId == 0) db.Templates.Add(template);
        await db.SaveChangesAsync();
        // Chỉ xóa ảnh cũ sau khi CSDL đã lưu ảnh mới
        if (form.Image is not null && oldImage != "") await DeleteImageAsync(oldImage);
        Success("Đã lưu mẫu thiệp.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Ẩn hoặc hiện mẫu bằng một lệnh UPDATE, rồi quay về đúng trang đang lọc.</summary>
    [HttpPost]
    public async Task<IActionResult> Toggle(int id, string? returnUrl)
    {
        await db.Templates.Where(t => t.TemplateId == id).ExecuteUpdateAsync(u => u.SetProperty(t => t.IsActive, t => !t.IsActive));
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    /// <summary>Chỉ xóa mẫu chưa ai dùng, vì thiệp đã gửi và gói đang chọn còn trỏ tới mẫu.</summary>
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (await db.Templates.FindAsync(id) is not { } template) return NotFound();
        if (await db.Cards.AnyAsync(c => c.TemplateId == id) || await db.Set<SubscriptionTemplate>().AnyAsync(t => t.TemplateId == id))
        {
            Error("Mẫu đã được dùng nên không xóa được. Bạn có thể ẩn mẫu.");
            return RedirectToAction(nameof(Index));
        }
        db.Templates.Remove(template);
        await db.SaveChangesAsync();
        await DeleteImageAsync(template.ImagePath);
        Success("Đã xóa mẫu thiệp.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Dọn ảnh không còn dùng. CSDL đã lưu xong nên kho ảnh lỗi chỉ để lại một file thừa, không báo lỗi cho Admin.</summary>
    private async Task DeleteImageAsync(string path)
    {
        try { await storage.DeleteAsync(path); }
        catch (Exception e) { log.LogWarning(e, "Không xóa được ảnh {Path}", path); }
    }

    /// <summary>Danh sách chọn danh mục cho bộ lọc và form.</summary>
    private async Task<SelectList> CategoriesAsync(int? selected) =>
        new(await db.Categories.OrderBy(c => c.DisplayOrder).ToListAsync(), nameof(Category.CategoryId), nameof(Category.Name), selected);
}

/// <summary>SC14 Phản hồi.</summary>
public class FeedbacksController(AppDbContext db) : AdminController
{
    /// <summary>UC13: phản hồi mới nhất đứng trước, có thể chỉ xem mục chưa đọc.</summary>
    public async Task<IActionResult> Index(bool unread = false, int page = 1)
    {
        var query = unread ? db.Feedbacks.Where(f => !f.IsRead) : db.Feedbacks;
        return View(await PagedList<Feedback>.CreateAsync(query.OrderByDescending(f => f.FeedbackId), page));
    }

    /// <summary>Đảo trạng thái đã đọc, giữ nguyên bộ lọc đang xem.</summary>
    [HttpPost]
    public async Task<IActionResult> Toggle(int id, bool unread)
    {
        await db.Feedbacks.Where(f => f.FeedbackId == id).ExecuteUpdateAsync(u => u.SetProperty(f => f.IsRead, f => !f.IsRead));
        return RedirectToAction(nameof(Index), new { unread });
    }
}
