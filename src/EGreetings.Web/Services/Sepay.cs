using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace EGreetings.Web.Services;

/// <summary>
/// Một giao dịch SePay báo qua webhook. Tên trường theo tài liệu SePay (docs.sepay.vn/tich-hop-webhooks.html).
/// </summary>
public record SepayTransfer(
    long Id, string? Gateway, string? TransactionDate, string? AccountNumber, string? Code,
    string? Content, string? TransferType, decimal TransferAmount, string? ReferenceCode);

/// <summary>Kết quả xử lý một giao dịch SePay.</summary>
public enum SepayOutcome
{
    /// <summary>Khớp mã, đủ tiền: đã duyệt và bật gói.</summary>
    Approved,
    /// <summary>Giao dịch này đã được ghi từ lần báo trước.</summary>
    Duplicate,
    /// <summary>Tiền ra, hoặc tiền vào tài khoản khác: không liên quan.</summary>
    Ignored,
    /// <summary>Nội dung không có mã thanh toán nào đang chờ.</summary>
    Unmatched,
    /// <summary>Có mã nhưng chuyển thiếu: để nguyên cho Admin xem.</summary>
    Underpaid
}

/// <summary>
/// Chuyển khoản tự xác nhận qua SePay: mỗi lần trả có một mã riêng, người dùng ghi mã đó vào nội dung chuyển khoản,
/// SePay thấy tiền vào thì gọi webhook. Tài khoản ngân hàng cá nhân dùng được, không cần đăng ký doanh nghiệp.
/// </summary>
public static partial class SepayCode
{
    // Bỏ I, O, 0, 1 để người dùng không gõ nhầm khi chép tay
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>Mã thanh toán dạng EG + 8 ký tự, ví dụ EG7KQ2M9XA.</summary>
    public static string New() => "EG" + RandomNumberGenerator.GetString(Alphabet, 8);

    [GeneratedRegex("EG[A-Z0-9]{8}", RegexOptions.IgnoreCase)]
    private static partial Regex Pattern(); // EG kèm 8 ký tự, xem New()

    /// <summary>
    /// Mọi chuỗi trông giống mã trong nội dung chuyển khoản. Ngân hàng hay chèn thêm chữ, đổi chữ hoa thành thường,
    /// nên tự tìm trong nội dung thay vì chỉ tin trường code của SePay.
    /// </summary>
    public static List<string> Find(SepayTransfer t) =>
        Pattern().Matches($"{t.Code} {t.Content}").Select(m => m.Value.ToUpperInvariant()).Distinct().ToList();

    /// <summary>Ảnh QR VietQR đã điền sẵn tài khoản, số tiền và nội dung (dịch vụ ảnh QR của SePay).</summary>
    public static string QrUrl(PlanOptions plan, decimal amount, string code) =>
        $"https://vietqr.app/img?acc={Uri.EscapeDataString(plan.AccountNumber)}&bank={Uri.EscapeDataString(plan.BankName)}" +
        $"&amount={amount:0}&des={code}&template=compact";

    /// <summary>Bật chuyển khoản tự xác nhận khi có khoá webhook và đủ thông tin tài khoản để vẽ mã QR.</summary>
    public static bool AutoConfirm(SepayOptions sepay, PlanOptions plan) =>
        !string.IsNullOrEmpty(sepay.ApiKey) && plan.AccountNumber != "" && plan.BankName != "";

    /// <summary>So khoá webhook trong thời gian không đổi để không lộ khoá qua thời gian phản hồi.</summary>
    public static bool KeyMatches(string? header, string? key) =>
        !string.IsNullOrEmpty(key) && header is not null &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(header), Encoding.UTF8.GetBytes("Apikey " + key));
}
