using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Data;

/// <summary>Tạo dữ liệu ban đầu. Chạy lại nhiều lần cũng không nhân đôi dữ liệu.</summary>
public class DbSeeder(AppDbContext db, UserManager<AppUser> users, RoleManager<IdentityRole> roles,
    IConfiguration config, IWebHostEnvironment env)
{
    public const string AdminRole = "Admin", UserRole = "User";

    public async Task SeedAsync()
    {
        foreach (var role in new[] { AdminRole, UserRole })
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));

        if ((await users.GetUsersInRoleAsync(AdminRole)).Count == 0) await CreateAdminAsync();

        // Chỉ thêm danh mục khi bảng còn trống, để không khôi phục thứ Admin đã đổi tên hoặc xóa
        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(Categories());
            await db.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Mật khẩu Admin lấy từ Seed:AdminPassword (User Secrets). Nếu chưa đặt thì sinh ngẫu nhiên
    /// và ghi ra App_Data/admin-login.txt, thư mục này không nằm trong mã nguồn.
    /// </summary>
    private async Task CreateAdminAsync()
    {
        var email = config["Seed:AdminEmail"] ?? "admin@egreetings.local";
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrEmpty(password))
        {
            password = RandomNumberGenerator.GetString("abcdefghjkmnpqrstuvwxyz23456789", 12) + "a7";
            var folder = Directory.CreateDirectory(Path.Combine(env.ContentRootPath, "App_Data"));
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "admin-login.txt"), $"{email}\n{password}\n");
        }
        var admin = new AppUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Quản trị viên" };
        var result = await users.CreateAsync(admin, password);
        if (!result.Succeeded)
            throw new InvalidOperationException("Không tạo được Admin: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(admin, AdminRole);
    }

    /// <summary>6 danh mục và 24 mẫu thiệp ban đầu. Ba giá trị sau slug là ngày, tháng của dịp (null nếu không cố định) và mô tả.</summary>
    private static List<Category> Categories() =>
    [
        Make(1, "Sinh nhật", "sinh-nhat", null, null, "Lời chúc tuổi mới cho người thân yêu",
            ("Bánh kem và nến", "Chúc mừng sinh nhật! Chúc bạn tuổi mới nhiều niềm vui và mọi điều ước đều thành thật."),
            ("Bóng bay rực rỡ", "Chúc bạn một ngày sinh nhật nhẹ như bóng bay và rực rỡ như nụ cười của bạn."),
            ("Hộp quà bất ngờ", "Món quà lớn nhất hôm nay là có bạn trên đời. Sinh nhật vui vẻ!"),
            ("Tiệc đêm đầy sao", "Thêm một tuổi, thêm thật nhiều điều đẹp. Chúc mừng sinh nhật bạn!")),
        Make(2, "Đám cưới", "dam-cuoi", null, null, "Chúc phúc cho ngày chung đôi",
            ("Nhẫn cưới", "Chúc hai bạn trăm năm hạnh phúc, mỗi ngày đều yêu nhau như ngày đầu."),
            ("Vòng hoa cưới", "Chúc cô dâu chú rể một hành trình mới ngập tràn yêu thương."),
            ("Đôi chim câu", "Từ hôm nay, mọi niềm vui đều nhân đôi. Chúc mừng đám cưới!"),
            ("Trái tim chung nhịp", "Chúc hai trái tim mãi chung một nhịp.")),
        Make(3, "Năm mới", "nam-moi", 1, 1, "Khởi đầu mới, lời chúc mới",
            ("Pháo hoa giao thừa", "Chúc mừng năm mới! Chúc bạn một năm rực rỡ và bình an."),
            ("Cành đào xuân", "Xuân về, chúc gia đình bạn sức khoẻ, sum vầy và nhiều may mắn."),
            ("Đèn lồng đỏ", "Chúc bạn năm mới an khang, thịnh vượng, vạn sự như ý."),
            ("Bình minh năm mới", "Một năm mới, một trang mới. Chúc bạn viết nên thật nhiều điều đẹp.")),
        Make(4, "Giáng sinh", "giang-sinh", 25, 12, "Ấm áp mùa Noel",
            ("Cây thông Noel", "Chúc bạn một mùa Giáng sinh an lành và ấm áp bên người thân."),
            ("Người tuyết", "Gửi bạn một cái ôm thật ấm giữa mùa đông. Giáng sinh vui vẻ!"),
            ("Quả châu đỏ", "Chúc bạn Giáng sinh lấp lánh niềm vui."),
            ("Đêm tuyết rơi", "Đêm nay tuyết rơi thật khẽ, mong mọi điều lành đến với bạn.")),
        Make(5, "Ngày Phụ nữ Việt Nam", "ngay-phu-nu-viet-nam", 20, 10, "Dành tặng những người phụ nữ bạn trân trọng",
            ("Bó hoa hồng", "Chúc bạn luôn xinh đẹp, mạnh mẽ và được yêu thương. Chúc mừng 20/10!"),
            ("Hoa tulip", "Cảm ơn vì đã luôn dịu dàng và kiên cường. Chúc mừng ngày 20/10!"),
            ("Bướm và hoa", "Chúc bạn mỗi ngày đều nở rộ theo cách của riêng mình."),
            ("Hoa sen", "Chúc người phụ nữ tôi trân trọng luôn bình an và hạnh phúc.")),
        Make(6, "Ngày Nhà giáo Việt Nam", "ngay-nha-giao-viet-nam", 20, 11, "Lời tri ân thầy cô",
            ("Trang sách tri ân", "Con cảm ơn thầy cô đã mở ra cho con những trang sách đầu tiên."),
            ("Táo đỏ và bút chì", "Kính chúc thầy cô sức khoẻ và luôn giữ ngọn lửa yêu nghề."),
            ("Bảng xanh phấn trắng", "Cảm ơn thầy cô vì từng nét phấn, từng lời dạy. Chúc mừng 20/11!"),
            ("Hoa hướng dương", "Như hoa hướng về mặt trời, chúng em luôn nhớ về thầy cô.")),
    ];

    /// <summary>Tạo một danh mục kèm các mẫu. Ảnh mẫu đặt tên theo slug và số thứ tự.</summary>
    private static Category Make(int order, string name, string slug, byte? day, byte? month, string description,
        params (string Title, string Message)[] templates) => new()
    {
        Name = name, Slug = slug, EventDay = day, EventMonth = month, Description = description, DisplayOrder = order,
        Templates = templates.Select((t, i) => new Template
        {
            Title = t.Title, DefaultMessage = t.Message, ImagePath = $"/img/templates/{slug}-{i + 1}.jpg"
        }).ToList()
    };
}
