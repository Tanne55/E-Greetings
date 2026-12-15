using System.Globalization;
using System.Text;

namespace EGreetings.Web.Domain;

/// <summary>Tạo đường dẫn thân thiện từ tên tiếng Việt, ví dụ "Sinh nhật" thành "sinh-nhat".</summary>
public static class Slug
{
    public static string From(string name)
    {
        var result = new StringBuilder();
        // FormD tách chữ và dấu thành hai ký tự riêng để bỏ dấu. Chữ đ không tách được nên đổi tay.
        foreach (var c in name.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD))
        {
            if (char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsAsciiLetterOrDigit(c)) result.Append(c);
            else if (result.Length > 0 && result[^1] != '-') result.Append('-');
        }
        return result.ToString().Trim('-');
    }
}
