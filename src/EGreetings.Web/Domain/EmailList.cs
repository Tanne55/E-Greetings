using System.Net.Mail;

namespace EGreetings.Web.Domain;

/// <summary>Kết quả tách một ô nhập nhiều email: địa chỉ hợp lệ, địa chỉ sai và địa chỉ trùng.</summary>
public record EmailList(IReadOnlyList<string> Valid, IReadOnlyList<string> Invalid, IReadOnlyList<string> Duplicates)
{
    private static readonly char[] Separators = ['\r', '\n', ',', ';'];

    /// <summary>
    /// Tách theo xuống dòng, dấu phẩy hoặc chấm phẩy. So trùng không phân biệt hoa thường
    /// vì hộp thư a@x.com và A@X.com là một.
    /// </summary>
    public static EmailList Parse(string? text)
    {
        List<string> valid = [], invalid = [], duplicates = [];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in (text ?? "").Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!IsValid(item)) invalid.Add(item);
            else if (!seen.Add(item)) duplicates.Add(item);
            else valid.Add(item);
        }
        return new(valid, invalid, duplicates);
    }

    /// <summary>
    /// Chỉ nhận địa chỉ thuần như ten@mien.com. Điều kiện Address == email loại dạng "Tên &lt;a@x.com&gt;".
    /// </summary>
    public static bool IsValid(string email) =>
        email.Length <= 256 && !email.Any(char.IsWhiteSpace)
        && MailAddress.TryCreate(email, out var address) && address.Address == email
        && address.Host.Contains('.') && !address.Host.EndsWith('.');
}
