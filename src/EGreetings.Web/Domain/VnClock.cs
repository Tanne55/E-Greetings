namespace EGreetings.Web.Domain;

/// <summary>
/// Đồng hồ dùng chung. CSDL lưu giờ UTC, còn kỳ phí, giờ gửi và báo cáo tính theo giờ Việt Nam (UTC+7).
/// Nhận TimeProvider để khi test có thể đặt ngày giờ tuỳ ý.
/// </summary>
public class VnClock(TimeProvider time)
{
    /// <summary>Số giờ lệch giữa Việt Nam và UTC. Việt Nam không đổi giờ theo mùa nên đây là hằng số.</summary>
    public const int Offset = 7;

    public DateTime UtcNow => time.GetUtcNow().UtcDateTime;
    public DateTime Now => ToVn(UtcNow);
    public DateOnly Today => DateOnly.FromDateTime(Now);

    /// <summary>Đổi giờ UTC đọc từ CSDL sang giờ Việt Nam để hiển thị.</summary>
    public static DateTime ToVn(DateTime utc) => utc.AddHours(Offset);

    /// <summary>Thời điểm UTC ứng với 00:00 của một ngày Việt Nam, dùng để lọc theo ngày.</summary>
    public static DateTime StartOfDayUtc(DateOnly day) => day.ToDateTime(TimeOnly.MinValue).AddHours(-Offset);
}
