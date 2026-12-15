using Microsoft.AspNetCore.Identity;

namespace EGreetings.Web.Data;

// Các trạng thái được lưu thành chữ trong CSDL để đọc trực tiếp bằng SQL vẫn hiểu.
public enum SubscriptionMode { Auto, Selected }
public enum SubscriptionStatus { Pending, Active, Inactive }
public enum PaymentStatus { Pending, Approved, Rejected }
public enum SendStatus { Sent, Failed }

/// <summary>Người dùng, mở rộng từ tài khoản có sẵn của ASP.NET Core Identity.</summary>
public class AppUser : IdentityUser
{
    public string FullName { get; set; } = "";
    /// <summary>false = bị Admin khoá, không đăng nhập được.</summary>
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

/// <summary>Danh mục: một dịp gửi thiệp.</summary>
public class Category
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string? Description { get; set; }
    /// <summary>Ngày và tháng của dịp. Để trống nếu dịp không cố định, như Sinh nhật.</summary>
    public byte? EventDay { get; set; }
    public byte? EventMonth { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public List<Template> Templates { get; set; } = [];
}

/// <summary>Mẫu thiệp do Admin đăng.</summary>
public class Template
{
    public int TemplateId { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string Title { get; set; } = "";
    /// <summary>Khoá ảnh trong kho lưu trữ (ổ đĩa hoặc Cloudflare R2), xem FileStorage.</summary>
    public string ImagePath { get; set; } = "";
    public string? DefaultMessage { get; set; }
    public bool IsActive { get; set; } = true;
    public string? CreatedById { get; set; }
    public AppUser? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Thiệp đã cá nhân hoá từ một mẫu.</summary>
public class Card
{
    public int CardId { get; set; }
    public int TemplateId { get; set; }
    public Template Template { get; set; } = null!;
    public string SenderId { get; set; } = "";
    public AppUser Sender { get; set; } = null!;
    /// <summary>null = gửi thủ công; có giá trị = do gói Subscribe gửi tự động.</summary>
    public int? SubscriptionId { get; set; }
    public Subscription? Subscription { get; set; }
    public string Message { get; set; } = "";
    public string? PhotoPath { get; set; }
    public string? YoutubeUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<CardTransaction> Transactions { get; set; } = [];
}

/// <summary>Một lần gửi thiệp tới một người nhận.</summary>
public class CardTransaction
{
    public int TransactionId { get; set; }
    public int CardId { get; set; }
    public Card Card { get; set; } = null!;
    public string RecipientEmail { get; set; } = "";
    public string Subject { get; set; } = "";
    public DateTime SentAt { get; set; }
    public SendStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>Gói trả phí theo tháng, mỗi ngày gửi một thiệp tới danh sách email.</summary>
public class Subscription
{
    public int SubscriptionId { get; set; }
    public string UserId { get; set; } = "";
    public AppUser User { get; set; } = null!;
    public SubscriptionMode Mode { get; set; }
    public string? Message { get; set; }
    public TimeOnly SendTime { get; set; } = new(8, 0);
    public SubscriptionStatus Status { get; set; }
    public DateOnly? StartDate { get; set; }
    /// <summary>Ngày cuối của kỳ đã trả. Qua ngày này gói tự tắt.</summary>
    public DateOnly? EndDate { get; set; }
    /// <summary>Ngày gửi gần nhất, chống gửi hai lần trong một ngày.</summary>
    public DateOnly? LastSentDate { get; set; }
    /// <summary>Vị trí mẫu kế tiếp khi gửi theo danh sách đã chọn.</summary>
    public int NextTemplateIndex { get; set; }
    public string? StatusNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<SubscriptionRecipient> Recipients { get; set; } = [];
    public List<SubscriptionTemplate> Templates { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
}

public class SubscriptionRecipient
{
    public int RecipientId { get; set; }
    public int SubscriptionId { get; set; }
    public string Email { get; set; } = "";
}

/// <summary>Bảng nối gói – mẫu thiệp, dùng khi người dùng tự chọn danh sách mẫu.</summary>
public class SubscriptionTemplate
{
    public int SubscriptionId { get; set; }
    public int TemplateId { get; set; }
    public Template Template { get; set; } = null!;
    public int SortOrder { get; set; }
}

/// <summary>Thanh toán cho một tháng của gói.</summary>
public class Payment
{
    public int PaymentId { get; set; }
    public int SubscriptionId { get; set; }
    public Subscription Subscription { get; set; } = null!;
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Mã giao dịch ngân hàng.</summary>
    public string TransferCode { get; set; } = "";
    /// <summary>Mã người dùng ghi vào nội dung chuyển khoản để SePay tự khớp, ví dụ EG7KQ2M9XA.</summary>
    public string? PayCode { get; set; }
    /// <summary>Mã giao dịch của SePay, duy nhất để một lần chuyển tiền không bị ghi hai lần.</summary>
    public long? SepayId { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>Admin đã duyệt. null khi SePay xác nhận vì hệ thống tự duyệt.</summary>
    public string? ReviewedById { get; set; }
    public AppUser? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? RejectReason { get; set; }
}

public class Feedback
{
    public int FeedbackId { get; set; }
    public string? UserId { get; set; }
    public AppUser? User { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Content { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}
