using System.Text.RegularExpressions;

namespace EGreetings.Tests;

/// <summary>Đề bài bắt buộc mọi khối code có comment. Test này đọc mã nguồn và chỉ ra hàm còn thiếu.</summary>
public class CommentTests
{
    // Dòng khai báo hàm: có từ khoá phạm vi, kiểu trả về, tên hàm và dấu mở ngoặc
    private static readonly Regex Method = new(
        @"^\s+(public|private|protected|internal)\s+(static\s+|async\s+|override\s+|virtual\s+)*[\w<>\[\]?,.() ]+?\s\w+(<\w+>)?\(", RegexOptions.Compiled);

    [Fact]
    public void Every_method_has_a_comment()
    {
        // Đi ngược từ thư mục chạy test tới thư mục gốc chứa file solution
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "EGreetings.sln"))) root = root.Parent;

        var missing = new[] { "src", "tests" }
            .SelectMany(d => Directory.EnumerateFiles(Path.Combine(root.FullName, d), "*.cs", SearchOption.AllDirectories))
            .Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj|Migrations)[\\/]"))
            .SelectMany(Missing).ToList();
        Assert.True(missing.Count == 0, "Hàm chưa có comment:\n" + string.Join("\n", missing));
    }

    /// <summary>Lớp gần nhất ở phía trên có comment ngay trước nó hay không.</summary>
    private static bool ClassHasComment(string[] lines, int i)
    {
        while (i >= 0 && !Regex.IsMatch(lines[i], @"\b(class|record|interface)\s+\w+")) i--;
        do i--; while (i >= 0 && lines[i].TrimStart().StartsWith('['));
        return i >= 0 && lines[i].TrimStart().StartsWith("//");
    }

    /// <summary>Liệt kê file:dòng của các hàm không có comment ở ngay trên, trên cùng dòng hoặc trong thân hàm.</summary>
    private static IEnumerable<string> Missing(string file)
    {
        var lines = File.ReadAllLines(file);
        for (var i = 0; i < lines.Length; i++)
        {
            if (!Method.IsMatch(lines[i]) || Regex.IsMatch(lines[i], @"\b(class|record|struct|new)\b[^(]*\(")) continue;
            // Dòng attribute nằm giữa comment và hàm thì bỏ qua
            var above = i - 1;
            while (above >= 0 && lines[above].TrimStart().StartsWith('[')) above--;
            if (above >= 0 && lines[above].TrimStart().StartsWith("//")) continue;
            // Hàm gọn trong một dòng thì comment của lớp là đủ
            if (lines[i].Contains("=>") && lines[i].TrimEnd().EndsWith(';') && ClassHasComment(lines, i)) continue;
            // Thân hàm kết thúc ở dấu } cùng mức thụt lề, hoặc ở dấu ; nếu là hàm một biểu thức
            var indent = lines[i].Length - lines[i].TrimStart().Length;
            var close = new string(' ', indent) + "}";
            var end = i;
            while (end < lines.Length - 1 && lines[end] != close && !(lines[end].TrimEnd().EndsWith(';') && !lines[i + 1].StartsWith(new string(' ', indent) + "{"))) end++;
            if (lines[i..(end + 1)].Any(l => Regex.IsMatch(l, @"(^|\s)//"))) continue;
            yield return $"{Path.GetFileName(file)}:{i + 1} {lines[i].Trim()}";
        }
    }
}
