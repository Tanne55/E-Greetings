using System.Net;
using EGreetings.Web.Data;
using EGreetings.Web.Domain;
using MimeKit;
using MimeKit.Utils;

namespace EGreetings.Web.Services;

/// <summary>Dựng email thiệp (SC20). Ảnh được nhúng thẳng vào thư nên xem được cả khi máy chủ đang tắt.</summary>
public class CardEmail(IFileStorage storage)
{
    /// <summary>Đọc ảnh một lần rồi dùng lại cho mọi người nhận của cùng một thiệp.</summary>
    public async Task<Func<string, MimeMessage>> PrepareAsync(Card card, string subject)
    {
        var template = await storage.ReadAsync(card.Template.ImagePath);
        var photo = card.PhotoPath is null ? null : await storage.ReadAsync(card.PhotoPath);
        return recipient => Build(card, subject, recipient, template, photo);
    }

    private static MimeMessage Build(Card card, string subject, string recipient, byte[]? template, byte[]? photo)
    {
        var sender = card.Sender.FullName;
        var body = new BodyBuilder();

        // Mọi chữ do người dùng nhập đều được mã hoá HTML, xuống dòng đổi thành <br>
        static string Encode(string text) => WebUtility.HtmlEncode(text).ReplaceLineEndings("<br>");
        string Image(byte[]? bytes, string path, string alt)
        {
            if (bytes is null) return "";
            var image = body.LinkedResources.Add(Path.GetFileName(path), bytes);
            image.ContentId = MimeUtils.GenerateMessageId();
            return $"""<img src="cid:{image.ContentId}" alt="{Encode(alt)}" width="520" style="display:block;width:100%;height:auto;border-radius:8px;margin:0 0 20px">""";
        }

        // Trình đọc email không phát được video nhúng, nên hiện ảnh thu nhỏ dẫn tới YouTube
        var video = YouTubeLink.GetVideoId(card.YoutubeUrl) is { } id
            ? $"""
               <a href="https://www.youtube.com/watch?v={id}" style="color:#C2185B;text-decoration:none">
               <img src="https://img.youtube.com/vi/{id}/hqdefault.jpg" alt="Video YouTube" width="520" style="display:block;width:100%;height:auto;border-radius:8px">
               <span style="display:block;margin:8px 0 20px">&#9654; Xem video trên YouTube</span></a>
               """
            : "";

        body.HtmlBody = $"""
            <!DOCTYPE html><html lang="vi"><body style="margin:0;background:#FFF8F5;padding:24px 12px;font-family:'Be Vietnam Pro',Segoe UI,Arial,sans-serif;color:#212529">
            <div style="max-width:520px;margin:0 auto;background:#fff;border-radius:12px;padding:24px">
            {Image(template, card.Template.ImagePath, card.Template.Title)}
            <p style="font-size:18px;line-height:1.6;margin:0 0 20px">{Encode(card.Message)}</p>
            {Image(photo, card.PhotoPath ?? "", "Ảnh kèm theo")}
            {video}
            <p style="margin:0;font-weight:600">{Encode(sender)}</p>
            </div>
            <p style="max-width:520px;margin:16px auto 0;text-align:center;font-size:13px;color:#6c757d">{Encode(sender)} gửi thiệp này qua E-Greetings. Trả lời thư này để nhắn lại cho người gửi.</p>
            </body></html>
            """;
        body.TextBody = $"{card.Message}\n\n{sender}\n{card.YoutubeUrl}".TrimEnd();

        var message = new MimeMessage { Subject = subject, Body = body.ToMessageBody() };
        message.To.Add(MailboxAddress.Parse(recipient));
        message.ReplyTo.Add(new MailboxAddress(sender, card.Sender.Email!));
        return message;
    }
}
