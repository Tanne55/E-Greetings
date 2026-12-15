using System.ComponentModel.DataAnnotations;
using EGreetings.Web.Data;

namespace EGreetings.Web.Models;

// Mỗi lớp là một form. Các thuộc tính kiểm tra được dùng cho cả trình duyệt (jQuery Validation) và máy chủ.

public class RegisterForm
{
    [Required(ErrorMessage = "Nhập họ tên."), StringLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
    public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(256)]
    public string Email { get; set; } = "";
    [RegularExpression(@"^\+?[0-9 ]{9,15}$", ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string? PhoneNumber { get; set; }
    [Required(ErrorMessage = "Nhập mật khẩu."), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[A-Za-zÀ-ỹ])(?=.*\d).{8,}$", ErrorMessage = "Mật khẩu chưa đủ 8 ký tự gồm chữ và số.")]
    public string Password { get; set; } = "";
    [Required(ErrorMessage = "Nhập lại mật khẩu."), DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    public string ConfirmPassword { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public class LoginForm
{
    [Required(ErrorMessage = "Nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Nhập mật khẩu."), DataType(DataType.Password)]
    public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class ForgotPasswordForm
{
    [Required(ErrorMessage = "Nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = "";
}

public class ResetPasswordForm
{
    [Required] public string Email { get; set; } = "";
    [Required] public string Token { get; set; } = "";
    [Required(ErrorMessage = "Nhập mật khẩu mới."), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[A-Za-zÀ-ỹ])(?=.*\d).{8,}$", ErrorMessage = "Mật khẩu chưa đủ 8 ký tự gồm chữ và số.")]
    public string Password { get; set; } = "";
    [Required(ErrorMessage = "Nhập lại mật khẩu."), DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    public string ConfirmPassword { get; set; } = "";
}

public class FeedbackForm
{
    [Required(ErrorMessage = "Nhập họ tên."), StringLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
    public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(256)]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Nhập nội dung."), StringLength(2000, ErrorMessage = "Tối đa 2000 ký tự.")]
    public string Content { get; set; } = "";
}

/// <summary>Cá nhân hoá thiệp (SC06) và cửa sổ gửi (SC07) nằm chung một form.</summary>
public class CardForm
{
    [Required(ErrorMessage = "Nhập lời nhắn."), StringLength(1000, ErrorMessage = "Tối đa 1000 ký tự.")]
    public string Message { get; set; } = "";
    public IFormFile? Photo { get; set; }
    [RegularExpression(@"^\s*https?://((www\.|m\.)?youtube\.com|youtu\.be)/.+$", ErrorMessage = "Dán link dạng youtube.com/watch?v=… hoặc youtu.be/…")]
    [StringLength(300, ErrorMessage = "Link quá dài.")]
    public string? YoutubeUrl { get; set; }
    [Required(ErrorMessage = "Nhập email người nhận.")]
    public string To { get; set; } = "";
    [Required(ErrorMessage = "Nhập tiêu đề."), StringLength(200, ErrorMessage = "Tối đa 200 ký tự.")]
    public string Subject { get; set; } = "";
}

/// <summary>Đăng ký hoặc sửa gói Subscribe (SC09).</summary>
public class PackageForm
{
    [Required(ErrorMessage = "Nhập danh sách email nhận.")]
    public string Emails { get; set; } = "";
    public SubscriptionMode Mode { get; set; }
    public List<int> TemplateIds { get; set; } = [];
    [StringLength(500, ErrorMessage = "Tối đa 500 ký tự.")]
    public string? Message { get; set; }
    [Required(ErrorMessage = "Chọn giờ gửi.")]
    public TimeOnly SendTime { get; set; } = new(8, 0);
    [RegularExpression(@"^[A-Za-z0-9._\-]{4,50}$", ErrorMessage = "Mã giao dịch gồm 4–50 chữ và số, không dấu.")]
    public string? TransferCode { get; set; }
}

public class CategoryForm
{
    public int CategoryId { get; set; }
    [Required(ErrorMessage = "Nhập tên danh mục."), StringLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
    public string Name { get; set; } = "";
    [StringLength(500, ErrorMessage = "Tối đa 500 ký tự.")]
    public string? Description { get; set; }
    [Range(1, 31, ErrorMessage = "Từ 1 đến 31.")] public byte? EventDay { get; set; }
    [Range(1, 12, ErrorMessage = "Từ 1 đến 12.")] public byte? EventMonth { get; set; }
    [Range(0, 999, ErrorMessage = "Từ 0 đến 999.")] public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class TemplateForm
{
    public int TemplateId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Chọn danh mục.")] public int CategoryId { get; set; }
    [Required(ErrorMessage = "Nhập tiêu đề."), StringLength(150, ErrorMessage = "Tối đa 150 ký tự.")]
    public string Title { get; set; } = "";
    [StringLength(1000, ErrorMessage = "Tối đa 1000 ký tự.")]
    public string? DefaultMessage { get; set; }
    public IFormFile? Image { get; set; }
    public string? ImagePath { get; set; }
    public bool IsActive { get; set; } = true;
}
