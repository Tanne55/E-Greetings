using System.Text.RegularExpressions;

namespace EGreetings.Web.Domain;

/// <summary>Nhận diện link YouTube. Chỉ giữ mã video nên không thể chèn địa chỉ lạ vào thiệp.</summary>
public static partial class YouTubeLink
{
    // Bắt buộc đúng tên miền YouTube; mã video luôn gồm 11 ký tự chữ, số, gạch ngang, gạch dưới.
    [GeneratedRegex(@"^https?://(?:(?:www\.|m\.)?youtube\.com/(?:watch\?(?:[^#\s]*&)?v=|shorts/|embed/)|youtu\.be/)([\w-]{11})(?:[?&#/].*)?$",
        RegexOptions.IgnoreCase | RegexOptions.ECMAScript)]
    private static partial Regex Pattern(); // mã video luôn dài 11 ký tự

    /// <summary>Trả về mã video, hoặc null nếu không phải link YouTube.</summary>
    public static string? GetVideoId(string? url)
    {
        var match = Pattern().Match(url?.Trim() ?? "");
        return match.Success ? match.Groups[1].Value : null;
    }
}
