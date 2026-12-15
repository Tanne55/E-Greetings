namespace EGreetings.Web.Domain;

/// <summary>Tính ngày của các dịp lễ, để chọn mẫu thiệp hằng ngày và gợi ý trên trang chủ.</summary>
public static class OccasionPicker
{
    /// <summary>
    /// Lần tới của một dịp, tính từ hôm nay. Nếu ngày dịp năm nay đã qua thì lấy năm sau.
    /// Trả về null với dịp không có ngày cố định, như Sinh nhật.
    /// </summary>
    public static DateOnly? Next(int? day, int? month, DateOnly today)
    {
        if (day is null || month is null) return null;
        var next = InYear(today.Year);
        return next < today ? InYear(today.Year + 1) : next;

        // Ngày 29/2 ở năm thường được lùi về ngày cuối tháng.
        DateOnly InYear(int year) => new(year, month.Value, Math.Min(day.Value, DateTime.DaysInMonth(year, month.Value)));
    }

    /// <summary>Đúng khi dịp rơi vào hôm nay hoặc trong <paramref name="days"/> ngày tới. Ngày 28/12 vẫn thấy dịp 1/1.</summary>
    public static bool IsNear(int? day, int? month, DateOnly today, int days = 7) =>
        Next(day, month, today) is { } next && next.DayNumber - today.DayNumber <= days;
}
