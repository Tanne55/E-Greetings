using System.Security.Claims;
using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using EGreetings.Web.Infrastructure;
using EGreetings.Web.Models;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Controllers;

/// <summary>SC01 Trang chủ và trang báo lỗi.</summary>
public class HomeController(AppDbContext db) : AppController
{
    /// <summary>Mỗi danh mục đang hiện có ít nhất một mẫu thì lấy 4 mẫu mới nhất.</summary>
    public async Task<IActionResult> Index()
    {
        var categories = await db.Categories.Where(c => c.IsActive && c.Templates.Any(t => t.IsActive)).OrderBy(c => c.DisplayOrder)
            .Include(c => c.Templates.Where(t => t.IsActive).OrderByDescending(t => t.CreatedAt).ThenBy(t => t.TemplateId).Take(4))
            .AsNoTracking().ToListAsync();
        return View(categories);
    }

    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), IgnoreAntiforgeryToken]
    public IActionResult Error(int code = 500) => View(code);
}

/// <summary>SC02 Thiệp theo dịp và SC03 Chi tiết mẫu.</summary>
public class CatalogController(AppDbContext db) : AppController
{
    /// <summary>UC03: các mẫu đang hiện của một dịp, tìm theo tiêu đề, 12 mẫu mỗi trang. Danh mục đã ẩn trả về 404.</summary>
    [HttpGet("/Category/{slug}")]
    public async Task<IActionResult> Category(string slug, string? q, int page = 1)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Slug == slug && c.IsActive);
        if (category is null) return NotFound();
        var templates = db.Templates.Where(t => t.CategoryId == category.CategoryId && t.IsActive);
        if (!string.IsNullOrWhiteSpace(q)) templates = templates.Where(t => t.Title.Contains(q.Trim()));
        ViewBag.Category = category;
        ViewBag.Query = q;
        return View(await PagedList<Template>.CreateAsync(templates.OrderByDescending(t => t.CreatedAt).ThenBy(t => t.TemplateId), page, 12));
    }

    /// <summary>UC04: chi tiết mẫu kèm tối đa 4 mẫu khác cùng dịp.</summary>
    [HttpGet("/Template/{id:int}")]
    public async Task<IActionResult> Template(int id)
    {
        var template = await db.Templates.Visible().Include(t => t.Category).FirstOrDefaultAsync(t => t.TemplateId == id);
        if (template is null) return NotFound();
        ViewBag.Others = await db.Templates.Where(t => t.CategoryId == template.CategoryId && t.IsActive && t.TemplateId != id)
            .OrderByDescending(t => t.CreatedAt).Take(4).ToListAsync();
        return View(template);
    }
}

/// <summary>SC08 Phản hồi. Khách cũng gửi được.</summary>
[Route("/Feedback")]
public class FeedbackController(AppDbContext db) : AppController
{
    [HttpGet]
    public IActionResult Index() => View(new FeedbackForm
    {
        // Điền sẵn khi đã đăng nhập
        FullName = User.FindFirstValue(AppSignInManager.FullNameClaim) ?? "", Email = User.FindFirstValue(ClaimTypes.Email) ?? ""
    });

    /// <summary>UC07: lưu phản hồi. Khách chưa đăng nhập thì UserId để trống.</summary>
    [HttpPost, EnableRateLimiting("forms")]
    public async Task<IActionResult> Index(FeedbackForm form)
    {
        if (!ModelState.IsValid) return View(form);
        db.Feedbacks.Add(new Feedback { UserId = User.Identity!.IsAuthenticated ? UserId : null, FullName = form.FullName, Email = form.Email, Content = form.Content });
        await db.SaveChangesAsync();
        Success("Cảm ơn bạn đã gửi phản hồi.");
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>Menu các dịp trên đầu trang, lấy từ CSDL theo thứ tự hiển thị.</summary>
public class CategoryMenuViewComponent(AppDbContext db) : ViewComponent
{
    /// <summary>Chỉ lấy danh mục đang hiện, theo thứ tự Admin đã đặt.</summary>
    public async Task<IViewComponentResult> InvokeAsync() =>
        View(await db.Categories.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).AsNoTracking().ToListAsync());
}
