using EGreetings.Web.Data;

namespace EGreetings.Web.Services;

/// <summary>Gửi một thiệp tới nhiều người nhận và ghi giao dịch. Dùng chung cho gửi thủ công và gói hằng ngày.</summary>
public class CardService(AppDbContext db, IMailer mailer, CardEmail email, ILogger<CardService> log)
{
    /// <summary>
    /// Thiệp truyền vào phải có sẵn Template và Sender. Mỗi người nhận một email riêng (không lộ địa chỉ của nhau)
    /// và một giao dịch. Lỗi ở một địa chỉ không làm dừng các địa chỉ còn lại.
    /// </summary>
    public async Task<(int Sent, int Failed)> SendAsync(Card card, IEnumerable<string> recipients, string subject,
        CancellationToken ct = default)
    {
        db.Cards.Add(card);
        await db.SaveChangesAsync(CancellationToken.None);

        int sent = 0, failed = 0;
        // Đọc ảnh một lần cho mọi người nhận. Chờ kết quả bên trong try bên dưới, để khi kho ảnh lỗi
        // thì từng người nhận vẫn có giao dịch ghi là Lỗi thay vì cả lượt gửi biến mất.
        var prepare = email.PrepareAsync(card, subject);
        foreach (var recipient in recipients)
        {
            ct.ThrowIfCancellationRequested();
            var transaction = new CardTransaction { CardId = card.CardId, RecipientEmail = recipient, Subject = subject };
            try
            {
                await mailer.SendAsync((await prepare)(recipient), ct);
                transaction.Status = SendStatus.Sent;
                sent++;
            }
            catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                log.LogWarning(e, "Gửi thiệp {CardId} thất bại", card.CardId);
                transaction.Status = SendStatus.Failed;
                transaction.ErrorMessage = e.Message.Length > 500 ? e.Message[..500] : e.Message;
                failed++;
            }
            // Lưu ngay sau mỗi email để mọi lần gửi đều có bản ghi, kể cả khi ứng dụng bị tắt giữa chừng
            db.CardTransactions.Add(transaction);
            await db.SaveChangesAsync(CancellationToken.None);
        }
        return (sent, failed);
    }
}
