using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EGreetings.Web.Services;

/// <summary>Gửi một email. Lỗi được ném ra để nơi gọi ghi vào giao dịch.</summary>
public interface IMailer
{
    Task SendAsync(MimeMessage message, CancellationToken ct = default);
}

/// <summary>Gửi qua Gmail SMTP. Giữ một kết nối cho cả lượt gửi để 10 email không phải đăng nhập 10 lần.</summary>
public sealed class SmtpMailer(IOptions<SmtpOptions> options) : IMailer, IAsyncDisposable
{
    private readonly SmtpClient _client = new() { Timeout = 15_000 };

    public async Task SendAsync(MimeMessage message, CancellationToken ct = default)
    {
        var o = options.Value;
        if (!_client.IsAuthenticated)
        {
            if (_client.IsConnected) await _client.DisconnectAsync(true, ct);
            // Bắt buộc mã hoá đường truyền vì sắp gửi mật khẩu ứng dụng
            await _client.ConnectAsync(o.Host, o.Port, o.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, ct);
            await _client.AuthenticateAsync(o.User!, o.Password!, ct);
        }
        // Gmail chỉ cho gửi bằng chính địa chỉ đã đăng nhập
        message.From.Clear();
        message.From.Add(new MailboxAddress("E-Greetings", o.User!));
        await _client.SendAsync(message, ct);
    }

    /// <summary>Đóng kết nối SMTP khi hết lượt gửi.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_client.IsConnected) await _client.DisconnectAsync(true);
        _client.Dispose();
    }
}

/// <summary>Khi chưa cấu hình Gmail: ghi thư thành file .eml để mở bằng Outlook hoặc Thunderbird.</summary>
public class OutboxMailer(IWebHostEnvironment env) : IMailer
{
    /// <summary>Tên file gồm thời điểm gửi và mã ngẫu nhiên, nên nhiều thư gửi cùng lúc không ghi đè nhau.</summary>
    public async Task SendAsync(MimeMessage message, CancellationToken ct = default)
    {
        var folder = Directory.CreateDirectory(Path.Combine(env.ContentRootPath, "App_Data", "outbox"));
        message.From.Clear();
        message.From.Add(new MailboxAddress("E-Greetings", "no-reply@egreetings.local"));
        await message.WriteToAsync(Path.Combine(folder.FullName, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.eml"), ct);
    }
}
