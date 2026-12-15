using EGreetings.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EGreetings.Tests;

/// <summary>Phần của R2 kiểm tra được mà không cần khoá thật hay mạng.</summary>
[Collection("app")]
public class R2Tests(AppFixture app)
{
    /// <summary>Chuyển sang R2 không được làm hỏng ảnh đã lưu trên ổ đĩa.</summary>
    [Fact]
    public async Task R2_gives_signed_links_and_still_serves_old_local_images()
    {
        var storage = new R2FileStorage(app.Services.GetRequiredService<IWebHostEnvironment>(),
            Options.Create(new R2Options { AccountId = "acc", AccessKeyId = "key", SecretAccessKey = "secret", Bucket = "cards" }));
        var url = storage.Url("templates/a.png");
        Assert.StartsWith("https://", url);
        Assert.Contains("acc.r2.cloudflarestorage.com", url);
        Assert.Contains("X-Amz-Signature=", url);
        Assert.Contains("templates/a.png", url);
        Assert.Equal("/img/templates/sinh-nhat-1.jpg", storage.Url("/img/templates/sinh-nhat-1.jpg"));
        Assert.NotEmpty((await storage.ReadAsync("/img/templates/sinh-nhat-1.jpg"))!);
    }

    /// <summary>Cloudflare hiện cả mã tài khoản lẫn địa chỉ S3, người cấu hình hay dán nhầm.</summary>
    [Theory]
    [InlineData("0123456789abcdef0123456789abcdef")]
    [InlineData("https://0123456789abcdef0123456789abcdef.r2.cloudflarestorage.com/cards")] // dán nguyên địa chỉ S3 API
    [InlineData(" 0123456789abcdef0123456789abcdef.r2.cloudflarestorage.com ")]
    public void R2_account_id_can_be_pasted_as_the_full_s3_address(string accountId)
    {
        var storage = new R2FileStorage(app.Services.GetRequiredService<IWebHostEnvironment>(),
            Options.Create(new R2Options { AccountId = accountId, AccessKeyId = "key", SecretAccessKey = "secret", Bucket = "cards" }));
        var url = storage.Url("cards/a.png");
        Assert.Matches("^https://[^/]*0123456789abcdef0123456789abcdef\\.r2\\.cloudflarestorage\\.com/", url);
    }
}
