namespace EGreetings.Web.Services;

/// <summary>Cấu hình gửi thư, mục Email:Smtp. Chưa có User và Password thì thư được ghi ra thư mục App_Data/outbox.</summary>
public class SmtpOptions
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    public bool Enabled => !string.IsNullOrEmpty(User) && !string.IsNullOrEmpty(Password);
}

/// <summary>Cấu hình Cloudflare R2, mục Storage:R2. Thiếu một giá trị thì ảnh lưu trên ổ đĩa máy.</summary>
public class R2Options
{
    public string? AccountId { get; set; }
    public string? AccessKeyId { get; set; }
    public string? SecretAccessKey { get; set; }
    public string? Bucket { get; set; }
    public bool Enabled => new[] { AccountId, AccessKeyId, SecretAccessKey, Bucket }.All(v => !string.IsNullOrEmpty(v));

    /// <summary>
    /// Mã tài khoản 32 ký tự. Người cấu hình hay dán nguyên địa chỉ S3 API
    /// (https://&lt;mã&gt;.r2.cloudflarestorage.com/&lt;bucket&gt;), nên lấy riêng phần mã ra.
    /// </summary>
    public string Account => System.Text.RegularExpressions.Regex.Match(AccountId ?? "", "[0-9a-fA-F]{32}") is { Success: true } m
        ? m.Value.ToLowerInvariant() : (AccountId ?? "").Trim();
}

/// <summary>
/// Cấu hình SePay, mục Sepay. ApiKey là khoá đặt cho webhook trên my.sepay.vn (kiểu xác thực API Key).
/// Có ApiKey và số tài khoản thì trang thanh toán hiện mã QR và gói tự bật khi tiền vào.
/// </summary>
public class SepayOptions
{
    public string? ApiKey { get; set; }
}

/// <summary>Phí gói và tài khoản nhận chuyển khoản, mục Subscription trong appsettings.json.</summary>
public class PlanOptions
{
    public int MonthlyFee { get; set; } = 50_000;
    public string BankName { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string AccountName { get; set; } = "";
}
