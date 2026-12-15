using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Infrastructure;

/// <summary>Thông tin phân trang cho thanh chuyển trang (_Pager).</summary>
public interface IPaged { int Page { get; } int Pages { get; } int Total { get; } }

/// <summary>Một trang dữ liệu. Chỉ tải đúng số dòng cần hiện từ CSDL.</summary>
public class PagedList<T> : List<T>, IPaged
{
    public int Page { get; private init; }
    public int Pages { get; private init; }
    public int Total { get; private init; }

    public static async Task<PagedList<T>> CreateAsync(IQueryable<T> query, int page, int size = 20)
    {
        var total = await query.CountAsync();
        var pages = Math.Max(1, (total + size - 1) / size);
        // Số trang trên địa chỉ có thể bị sửa tay, nên kéo về khoảng hợp lệ
        page = Math.Clamp(page, 1, pages);
        var list = new PagedList<T> { Page = page, Pages = pages, Total = total };
        list.AddRange(await query.Skip((page - 1) * size).Take(size).ToListAsync());
        return list;
    }
}
