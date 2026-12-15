using System.Security.Claims;
using EGreetings.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace EGreetings.Web.Services;

/// <summary>Bổ sung hai luật cho đăng nhập: tài khoản bị khoá không vào được, và lưu họ tên vào phiên để hiện trên menu.</summary>
public class AppSignInManager(UserManager<AppUser> users, IHttpContextAccessor context,
    IUserClaimsPrincipalFactory<AppUser> claims, IOptions<IdentityOptions> options, ILogger<SignInManager<AppUser>> log,
    IAuthenticationSchemeProvider schemes, IUserConfirmation<AppUser> confirmation)
    : SignInManager<AppUser>(users, context, claims, options, log, schemes, confirmation)
{
    public const string FullNameClaim = "FullName";

    public override async Task<bool> CanSignInAsync(AppUser user) => user.IsActive && await base.CanSignInAsync(user);

    /// <summary>Cất họ tên vào phiên đăng nhập để thanh menu và form không phải đọc lại CSDL.</summary>
    public override async Task<ClaimsPrincipal> CreateUserPrincipalAsync(AppUser user)
    {
        var principal = await base.CreateUserPrincipalAsync(user);
        ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(FullNameClaim, user.FullName));
        return principal;
    }
}

/// <summary>Xử lý lần đầu đăng nhập bằng Google: tạo tài khoản mới hoặc liên kết với tài khoản cùng email.</summary>
public class ExternalLoginService(UserManager<AppUser> users)
{
    /// <summary>Trả về null khi Google không cung cấp email.</summary>
    public async Task<AppUser?> FindOrCreateAsync(ExternalLoginInfo info)
    {
        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(email)) return null;

        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AppUser
            {
                UserName = email, Email = email, EmailConfirmed = true,
                FullName = info.Principal.FindFirstValue(ClaimTypes.Name) is { Length: > 0 and <= 100 } name ? name : email.Split('@')[0]
            };
            Check(await users.CreateAsync(user));
            Check(await users.AddToRoleAsync(user, DbSeeder.UserRole));
        }
        else if (!user.EmailConfirmed)
        {
            // Tài khoản này từng được tạo bằng mật khẩu mà chưa ai chứng minh là chủ email.
            // Google vừa chứng minh, nên gỡ mật khẩu cũ để người đăng ký hộ không vào được nữa.
            user.EmailConfirmed = true;
            Check(await users.RemovePasswordAsync(user));
            Check(await users.UpdateSecurityStampAsync(user));
        }
        Check(await users.AddLoginAsync(user, info));
        return user;
    }

    /// <summary>Identity báo lỗi qua kết quả trả về chứ không ném; ném ra ở đây để không đi tiếp với tài khoản tạo dở.</summary>
    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}

/// <summary>Identity có sẵn luật "phải có số" nhưng không có luật "phải có chữ", nên bổ sung ở đây.</summary>
public class LetterPasswordValidator : IPasswordValidator<AppUser>
{
    /// <summary>Chấp nhận mọi chữ cái Unicode, kể cả chữ tiếng Việt có dấu.</summary>
    public Task<IdentityResult> ValidateAsync(UserManager<AppUser> manager, AppUser user, string? password) => Task.FromResult(
        password?.Any(char.IsLetter) == true ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError { Code = "PasswordRequiresLetter", Description = "Mật khẩu phải có ít nhất một chữ cái." }));
}

/// <summary>Câu báo lỗi tài khoản bằng tiếng Việt.</summary>
public class VietnameseIdentityErrors : IdentityErrorDescriber
{
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "Email này đã có tài khoản.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), "Email này đã có tài khoản.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "Email chứa ký tự không được hỗ trợ.");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Email không hợp lệ.");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"Mật khẩu phải có ít nhất {length} ký tự.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "Mật khẩu phải có ít nhất một chữ số.");
    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "Liên kết đã hết hạn hoặc đã được dùng.");
    private static IdentityError Error(string code, string text) => new() { Code = code, Description = text };
}
