namespace EGreetings.Web.Domain;

/// <summary>Kỳ phí của gói Subscribe: trọn một tháng dương lịch.</summary>
public record BillingPeriod(DateOnly Start, DateOnly End)
{
    /// <summary>Kỳ chứa một ngày bất kỳ.</summary>
    public static BillingPeriod Of(DateOnly day)
    {
        var start = new DateOnly(day.Year, day.Month, 1);
        return new(start, start.AddMonths(1).AddDays(-1));
    }

    public BillingPeriod Next() => Of(End.AddDays(1));

    /// <summary>
    /// Kỳ đầu tiên chưa trả, tính từ tháng này. Mặc định chỉ cho trả trước tối đa 1 tháng;
    /// đã trả hết thì trả về null.
    /// </summary>
    public static BillingPeriod? FirstUnpaid(DateOnly today, IEnumerable<DateOnly> paidStarts, int monthsAhead = 1)
    {
        var paid = paidStarts.ToHashSet();
        var period = Of(today);
        for (var i = 0; i <= monthsAhead; i++, period = period.Next())
            if (!paid.Contains(period.Start)) return period;
        return null;
    }
}
