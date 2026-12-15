using System.Net;
using EGreetings.Web.Data;
using EGreetings.Web.Infrastructure;
using EGreetings.Web.Models;
using EGreetings.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MimeKit;

namespace EGreetings.Web.Controllers;

/// <summary>UC01, UC02: đăng ký, đăng nhập bằng mật khẩu hoặc Google, quên mật khẩu.</summary>
public class AccountController(UserManager<AppUser> users, SignInManager<AppUser> signIn, ExternalLoginService external, IMailer mailer,
    ILogger<AccountController> log)
    : AppController
{
    private const string LockedMessage = "Tài khoản đã bị khoá. Vui lòng liên hệ quản trị viên.";

    public IActionResult Register(string? returnUrl) => View(new RegisterForm { ReturnUrl = returnUrl });

    [HttpPost, EnableRateLimiting("forms")]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var user = new AppUser { UserName = form.Email, Email = form.Email, FullName = form.FullName.Trim(), PhoneNumber = form.PhoneNumber };
        var result = await users.CreateAsync(user, form.Password);
        if (!result.Succeeded)
        {
            // Lỗi nào của ô nào thì hiện dưới ô đó; email trùng sinh hai lỗi giống nhau nên lọc lại
            foreach (var e in result.Errors.DistinctBy(e => e.Description))
                ModelState.AddModelError(e.Code.StartsWith("Password") ? nameof(form.Password) : nameof(form.Email), e.Description);
            return View(form);
        }
        await users.AddToRoleAsync(user, DbSeeder.UserRole);
        await signIn.SignInAsync(user, isPersistent: false);
        Success($"Chào mừng {user.FullName}!");
        return Back(form.ReturnUrl);
    }

    public IActionResult Login(string? returnUrl) => View(new LoginForm { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await signIn.PasswordSignInAsync(form.Email, form.Password, form.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            var user = await users.FindByNameAsync(form.Email);
            // Admin luôn vào trang quản trị, trừ khi đang mở dở một trang quản trị cụ thể
            return await users.IsInRoleAsync(user!, DbSeeder.AdminRole) && form.ReturnUrl?.StartsWith("/Admin") != true ? Redirect("/Admin") : Back(form.ReturnUrl);
        }
        ModelState.AddModelError("", result.IsLockedOut ? "Bạn đã nhập sai 5 lần. Vui lòng thử lại sau 5 phút."
            : result.IsNotAllowed ? LockedMessage : "Email hoặc mật khẩu không đúng.");
        return View(form);
    }

    /// <summary>Đăng xuất chỉ nhận POST, để một liên kết ở trang khác không thể tự đăng xuất người dùng.</summary>
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return Redirect("/");
    }

    /// <summary>Chuyển sang trang đăng nhập của Google.</summary>
    [HttpPost]
    public IActionResult ExternalLogin(string provider, string? returnUrl) => Challenge(
        signIn.ConfigureExternalAuthenticationProperties(provider, Url.Action(nameof(ExternalCallback), new { returnUrl })), provider);

    /// <summary>Google đã xác nhận xong và trả người dùng về đây.</summary>
    public async Task<IActionResult> ExternalCallback(string? returnUrl)
    {
        var info = await signIn.GetExternalLoginInfoAsync();
        if (info is null) return Fail("Đăng nhập bằng Google chưa hoàn tất.");
        var result = await signIn.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false);
        if (result.Succeeded) return Back(returnUrl);
        if (result.IsNotAllowed || result.IsLockedOut) return Fail(LockedMessage);

        // Lần đầu dùng Google: tạo hoặc liên kết tài khoản rồi đăng nhập
        if (await external.FindOrCreateAsync(info) is not { } user) return Fail("Google không cung cấp email của bạn.");
        if (!await signIn.CanSignInAsync(user)) return Fail(LockedMessage);
        await signIn.SignInAsync(user, isPersistent: false, info.LoginProvider);
        Success($"Chào mừng {user.FullName}!");
        return Back(returnUrl);

        IActionResult Fail(string text)
        {
            Error(text);
            return RedirectToAction(nameof(Login), new { returnUrl });
        }
    }

    public IActionResult ForgotPassword() => View(new ForgotPasswordForm());

    [HttpPost, EnableRateLimiting("forms")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordForm form)
    {
        if (!ModelState.IsValid) return View(form);
        if (await users.FindByEmailAsync(form.Email) is { IsActive: true } user)
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var link = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, token }, Request.Scheme)!;
            var message = new MimeMessage
            {
                Subject = "Đặt lại mật khẩu E-Greetings",
                Body = new TextPart("html") { Text = $"<p>Chào {WebUtility.HtmlEncode(user.FullName)},</p><p><a href=\"{WebUtility.HtmlEncode(link)}\">Bấm vào đây để đặt mật khẩu mới</a>. Bỏ qua thư này nếu bạn không yêu cầu.</p>" }
            };
            message.To.Add(MailboxAddress.Parse(user.Email!));
            // Lỗi gửi thư chỉ ghi log, để câu trả lời không cho biết email có tài khoản hay không
            try { await mailer.SendAsync(message); }
            catch (Exception e) { log.LogError(e, "Không gửi được thư đặt lại mật khẩu"); }
        }
        // Luôn báo giống nhau để không lộ email nào có tài khoản
        Success("Nếu email có tài khoản, bạn sẽ nhận được thư hướng dẫn.");
        return RedirectToAction(nameof(Login));
    }

    public IActionResult ResetPassword(string email, string token) => View(new ResetPasswordForm { Email = email, Token = token });

    [HttpPost, EnableRateLimiting("forms")]
    public async Task<IActionResult> ResetPassword(ResetPasswordForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var user = await users.FindByEmailAsync(form.Email);
        var result = user is null ? IdentityResult.Failed(users.ErrorDescriber.InvalidToken())
            : await users.ResetPasswordAsync(user, form.Token, form.Password);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", result.Errors.First().Description);
            return View(form);
        }
        // Mở được liên kết trong thư nghĩa là đúng chủ email
        user!.EmailConfirmed = true;
        await users.UpdateAsync(user);
        Success("Đã đổi mật khẩu. Mời bạn đăng nhập.");
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied() => Forbidden();
    /// <summary>Trang báo không đủ quyền, giữ đúng mã HTTP 403 thay vì 200.</summary>
    private ViewResult Forbidden()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("~/Views/Home/Error.cshtml", 403);
    }
}
