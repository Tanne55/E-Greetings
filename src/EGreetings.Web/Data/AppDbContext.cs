using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EGreetings.Web.Data;

/// <summary>Cấu hình bảng, cột và ràng buộc của CSDL EGreetingsDb (mục 8 của SRS).</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Template> Templates => Set<Template>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<CardTransaction> CardTransactions => Set<CardTransaction>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Mọi trạng thái lưu thành chữ, kiểu varchar(10)
        builder.Properties<SubscriptionMode>().HaveConversion<string>().HaveColumnType("varchar(10)");
        builder.Properties<SubscriptionStatus>().HaveConversion<string>().HaveColumnType("varchar(10)");
        builder.Properties<PaymentStatus>().HaveConversion<string>().HaveColumnType("varchar(10)");
        builder.Properties<SendStatus>().HaveConversion<string>().HaveColumnType("varchar(10)");
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(100);
            e.Property(x => x.PhoneNumber).HasMaxLength(20);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        builder.Entity<Category>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Slug).HasColumnType("varchar(120)");
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Name).IsUnique();
            e.HasIndex(x => x.Slug).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Categories_EventDay", "[EventDay] BETWEEN 1 AND 31");
                t.HasCheckConstraint("CK_Categories_EventMonth", "[EventMonth] BETWEEN 1 AND 12");
            });
        });

        builder.Entity<Template>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(150);
            e.Property(x => x.ImagePath).HasMaxLength(300);
            e.Property(x => x.DefaultMessage).HasMaxLength(1000);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => new { x.CategoryId, x.IsActive });
            e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById);
        });

        builder.Entity<Card>(e =>
        {
            e.Property(x => x.Message).HasMaxLength(1000);
            e.Property(x => x.PhotoPath).HasMaxLength(300);
            e.Property(x => x.YoutubeUrl).HasMaxLength(300);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId);
        });

        builder.Entity<CardTransaction>(e =>
        {
            e.HasKey(x => x.TransactionId);
            e.Property(x => x.RecipientEmail).HasMaxLength(256);
            e.Property(x => x.Subject).HasMaxLength(200);
            e.Property(x => x.ErrorMessage).HasMaxLength(500);
            e.Property(x => x.SentAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.SentAt);
            e.ToTable(t => t.HasCheckConstraint("CK_CardTransactions_Status", "[Status] IN ('Sent','Failed')"));
        });

        builder.Entity<Subscription>(e =>
        {
            e.Property(x => x.Message).HasMaxLength(500);
            e.Property(x => x.StatusNote).HasMaxLength(300);
            e.Property(x => x.SendTime).HasColumnType("time(0)").HasDefaultValueSql("'08:00'");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // FR-13: mỗi người tối đa một gói đang chờ duyệt hoặc đang hoạt động
            e.HasIndex(x => x.UserId, "UX_Subscriptions_UserId_Open").IsUnique()
                .HasFilter("[Status] IN ('Pending','Active')");
            e.HasMany(x => x.Recipients).WithOne().HasForeignKey(x => x.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Templates).WithOne().HasForeignKey(x => x.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Subscriptions_Mode", "[Mode] IN ('Auto','Selected')");
                t.HasCheckConstraint("CK_Subscriptions_Status", "[Status] IN ('Pending','Active','Inactive')");
            });
        });

        builder.Entity<SubscriptionRecipient>(e =>
        {
            e.ToTable("SubscriptionRecipients").HasKey(x => x.RecipientId);
            e.Property(x => x.Email).HasMaxLength(256);
            e.HasIndex(x => new { x.SubscriptionId, x.Email }).IsUnique();
        });

        builder.Entity<SubscriptionTemplate>().ToTable("SubscriptionTemplates").HasKey(x => new { x.SubscriptionId, x.TemplateId });

        builder.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.TransferCode).HasColumnType("varchar(100)");
            e.Property(x => x.RejectReason).HasMaxLength(300);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedById);
            // SePay có thể báo lại cùng một giao dịch; mã thanh toán không được trùng giữa hai khoản
            e.Property(x => x.PayCode).HasColumnType("varchar(20)");
            e.HasIndex(x => x.PayCode).IsUnique();
            e.HasIndex(x => x.SepayId).IsUnique();
            // Mỗi tháng chỉ có một thanh toán còn hiệu lực
            e.HasIndex(x => new { x.SubscriptionId, x.PeriodStart }).IsUnique().HasFilter("[Status] <> 'Rejected'");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0");
                t.HasCheckConstraint("CK_Payments_Period", "[PeriodEnd] >= [PeriodStart]");
                t.HasCheckConstraint("CK_Payments_Status", "[Status] IN ('Pending','Approved','Rejected')");
            });
        });

        builder.Entity<Feedback>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.Content).HasMaxLength(2000);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        // Không cho xóa dây chuyền dữ liệu nghiệp vụ, trừ hai bảng con của gói đã khai báo ở trên
        foreach (var key in builder.Model.GetEntityTypes()
                     .Where(t => t.ClrType.Namespace == typeof(Card).Namespace && t.ClrType != typeof(SubscriptionRecipient))
                     .SelectMany(t => t.GetForeignKeys())
                     .Where(k => !(k.DeclaringEntityType.ClrType == typeof(SubscriptionTemplate) && k.PrincipalEntityType.ClrType == typeof(Subscription))))
            key.DeleteBehavior = DeleteBehavior.Restrict;
    }
}

public static class TemplateQueries
{
    /// <summary>Mẫu được hiện ra ngoài: bản thân mẫu và danh mục của nó đều đang bật.</summary>
    public static IQueryable<Template> Visible(this IQueryable<Template> query) =>
        query.Where(t => t.IsActive && t.Category.IsActive);
}
