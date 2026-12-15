using EGreetings.Web.Data;
using EGreetings.Web.Domain;

namespace EGreetings.Web.Infrastructure;

/// <summary>Cách hiển thị ngày giờ, tiền và trạng thái, dùng chung cho mọi trang.</summary>
public static class Display
{
    /// <summary>Giờ UTC trong CSDL thành "03/12/2026 14:05" theo giờ Việt Nam.</summary>
    public static string Vn(this DateTime utc) => VnClock.ToVn(utc).ToString("dd/MM/yyyy HH:mm");
    public static string Vn(this DateOnly date) => date.ToString("dd/MM/yyyy");
    public static string Vnd(this decimal amount) => amount.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + " đ";

    // Mỗi trạng thái có tên tiếng Việt và màu nhãn của Bootstrap
    public static (string Text, string Color) Label(this SubscriptionStatus s) => s switch
    {
        SubscriptionStatus.Pending => ("Chờ thanh toán", "warning"),
        SubscriptionStatus.Active => ("Đang hoạt động", "success"),
        _ => ("Đã tắt", "secondary")
    };
    public static (string Text, string Color) Label(this PaymentStatus s) => s switch
    {
        PaymentStatus.Pending => ("Chờ duyệt", "warning"),
        PaymentStatus.Approved => ("Đã duyệt", "success"),
        _ => ("Từ chối", "danger")
    };
    /// <summary>Chữ và màu nhãn cho trạng thái gửi thiệp.</summary>
    public static (string Text, string Color) Label(this SendStatus s) =>
        s == SendStatus.Sent ? ("Đã gửi", "success") : ("Lỗi", "danger");
    /// <summary>Khoản có mã giao dịch SePay là do SePay tự xác nhận.</summary>
    public static string Method(this Payment p) => p.SepayId is not null ? "Chuyển khoản (SePay)" : "Chuyển khoản";
    public static string Label(this SubscriptionMode m) => m == SubscriptionMode.Auto ? "Tự động theo dịp" : "Theo danh sách đã chọn";
}
