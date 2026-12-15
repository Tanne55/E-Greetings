using EGreetings.Web.Domain;

namespace EGreetings.Tests;

/// <summary>Kiểm tra các luật nghiệp vụ thuần, không cần CSDL.</summary>
public class DomainTests
{
    /// <summary>Nhận cả ba cách ngăn cách, bỏ dòng trống và chỉ ra dòng sai.</summary>
    [Fact]
    public void EmailList_splits_lines_commas_semicolons_and_reports_bad_rows()
    {
        var r = EmailList.Parse("a@x.com\r\nB@x.com, a@X.com; wrong\n\n");
        Assert.Equal(["a@x.com", "B@x.com"], r.Valid);
        Assert.Equal(["a@X.com"], r.Duplicates);
        Assert.Equal(["wrong"], r.Invalid);
    }

    /// <summary>Địa chỉ kèm tên hiển thị hoặc nhiều @ có thể chèn thêm người nhận, nên phải từ chối.</summary>
    [Theory]
    [InlineData("Tân <a@x.com>")]   // dạng có tên hiển thị không phải địa chỉ thuần
    [InlineData("a@x")]             // thiếu tên miền cấp cao
    [InlineData("a b@x.com")]
    public void EmailList_rejects_non_plain_addresses(string text) =>
        Assert.Empty(EmailList.Parse(text.Replace(" ", " ")).Valid);

    /// <summary>Chỉ nhận tên miền YouTube thật, không nhận trang giả có chữ youtube.</summary>
    [Theory]
    [InlineData("https://youtu.be/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=3", "dQw4w9WgXcQ")]
    [InlineData("https://m.youtube.com/watch?t=3&v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://evil.com/watch?v=dQw4w9WgXcQ", null)]
    [InlineData("https://youtu.be/<script>", null)]
    [InlineData("javascript:alert(1)", null)]
    [InlineData(null, null)]
    public void YouTubeLink_accepts_only_youtube(string? url, string? id) =>
        Assert.Equal(id, YouTubeLink.GetVideoId(url));

    /// <summary>Chỉ được trả trước tối đa một tháng.</summary>
    [Fact]
    public void FirstUnpaid_returns_this_month_then_next_then_null()
    {
        var today = new DateOnly(2026, 12, 3);
        var dec = new DateOnly(2026, 12, 1);
        var jan = new DateOnly(2027, 1, 1);
        Assert.Equal(new BillingPeriod(dec, new(2026, 12, 31)), BillingPeriod.FirstUnpaid(today, []));
        Assert.Equal(new BillingPeriod(jan, new(2027, 1, 31)), BillingPeriod.FirstUnpaid(today, [dec]));
        Assert.Null(BillingPeriod.FirstUnpaid(today, [dec, jan]));
    }

    /// <summary>Ngày 28/12 phải thấy dịp 1/1 của năm sau.</summary>
    [Fact]
    public void IsNear_wraps_new_year()
    {
        Assert.True(OccasionPicker.IsNear(1, 1, new(2026, 12, 28)));
        Assert.True(OccasionPicker.IsNear(25, 12, new(2026, 12, 25)));
        Assert.False(OccasionPicker.IsNear(25, 12, new(2026, 12, 26)));
        Assert.False(OccasionPicker.IsNear(25, 12, new(2026, 12, 17)));
        Assert.False(OccasionPicker.IsNear(null, null, new(2026, 12, 25)));
    }

    /// <summary>Năm không nhuận thì dịp 29/2 được tính vào 28/2.</summary>
    [Fact]
    public void IsNear_handles_29_February_in_a_common_year() =>
        Assert.True(OccasionPicker.IsNear(29, 2, new(2027, 2, 25)));

    [Theory]
    [InlineData("Ngày Phụ nữ Việt Nam", "ngay-phu-nu-viet-nam")]
    [InlineData("  Đám cưới!! 2026 ", "dam-cuoi-2026")]
    public void Slug_removes_vietnamese_marks(string name, string slug) => Assert.Equal(slug, Slug.From(name));
}
