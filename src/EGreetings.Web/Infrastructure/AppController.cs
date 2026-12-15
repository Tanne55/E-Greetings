using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace EGreetings.Web.Infrastructure;

/// <summary>Lớp cha của mọi controller: thông báo góc màn hình và mã người đang đăng nhập.</summary>
public abstract class AppController : Controller
{
    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    protected void Success(string text) => TempData["Success"] = text;
    protected void Error(string text) => TempData["Error"] = text;

    /// <summary>Báo lỗi nếu có, ngược lại báo thành công.</summary>
    protected void Report(string? error, string success)
    {
        if (error is null) Success(success);
        else Error(error);
    }

    /// <summary>Chỉ quay về địa chỉ trong trang web, tránh bị lợi dụng để dẫn sang trang lạ.</summary>
    protected IActionResult Back(string? returnUrl) => Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : Redirect("/");
}
