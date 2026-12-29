using FlowerShop.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderImage> OrderImages => Set<OrderImage>();
    public DbSet<OrderCompletionPaymentAdjustmentRequest> OrderCompletionPaymentAdjustmentRequests => Set<OrderCompletionPaymentAdjustmentRequest>();
    public DbSet<CashTransaction> CashTransactions => Set<CashTransaction>();
    public DbSet<OrderLog> OrderLogs => Set<OrderLog>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<GreetingCard> GreetingCards => Set<GreetingCard>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(x => x.Username)
            .IsUnique();

        modelBuilder.Entity<Customer>()
            .HasIndex(x => x.Phone)
            .IsUnique();

        modelBuilder.Entity<Customer>()
            .HasIndex(x => x.UpdatedAt)
            .HasDatabaseName("IX_Customers_UpdatedAt");

        modelBuilder.Entity<Product>()
            .Property(x => x.Price)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Product>()
            .HasIndex(x => new { x.IsActive, x.UpdatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Products_IsActive_UpdatedAt");

        modelBuilder.Entity<Product>()
            .HasIndex(x => x.UpdatedAt)
            .IsDescending()
            .HasDatabaseName("IX_Products_UpdatedAt");

        modelBuilder.Entity<Product>()
            .HasMany(x => x.Images)
            .WithOne(x => x.Product!)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Order>()
            .HasIndex(x => x.OrderCode)
            .IsUnique();

        modelBuilder.Entity<Order>()
            .HasIndex(x => x.Status)
            .HasDatabaseName("IX_Orders_Status");

        modelBuilder.Entity<Order>()
            .HasIndex(x => x.CustomerPhone)
            .HasDatabaseName("IX_Orders_CustomerPhone");

        modelBuilder.Entity<Order>()
            .HasIndex(x => x.CreatedAt)
            .IsDescending()
            .HasDatabaseName("IX_Orders_CreatedAt");

        modelBuilder.Entity<Order>()
            .HasIndex(x => x.UpdatedAt)
            .IsDescending()
            .HasDatabaseName("IX_Orders_UpdatedAt");

        modelBuilder.Entity<Order>()
            .HasIndex(x => new { x.DeliveryTime, x.CreatedAt, x.Id })
            .IsDescending(true, true, true)
            .HasDatabaseName("IX_Orders_DeliveryTime_CreatedAt_Id");

        modelBuilder.Entity<Order>()
            .HasIndex(x => new { x.Status, x.DeliveryTime })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Orders_Status_DeliveryTime");

        modelBuilder.Entity<Order>()
            .Property(x => x.OrderSource)
            .HasMaxLength(30);

        modelBuilder.Entity<Order>()
            .Property(x => x.DeliveryType)
            .HasMaxLength(30);

        modelBuilder.Entity<Order>()
            .Property(x => x.TotalAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(x => x.DepositAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(x => x.DepositPaymentMethod)
            .HasMaxLength(20);

        modelBuilder.Entity<Order>()
            .Property(x => x.CompletionPaymentAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(x => x.CompletionPaymentMethod)
            .HasMaxLength(20);

        modelBuilder.Entity<Order>()
            .Property(x => x.TotalPaidAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .HasMany(x => x.Items)
            .WithOne(x => x.Order!)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Order>()
            .HasMany(x => x.Images)
            .WithOne(x => x.Order!)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Order>()
            .HasMany(x => x.Logs)
            .WithOne(x => x.Order!)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Order>()
            .HasMany(x => x.CompletionPaymentAdjustmentRequests)
            .WithOne(x => x.Order!)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OrderItem>()
            .Property(x => x.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<OrderItem>()
            .Property(x => x.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<OrderImage>()
            .HasIndex(x => x.OrderId)
            .HasDatabaseName("IX_OrderImages_OrderId");

        modelBuilder.Entity<OrderLog>()
            .HasIndex(x => new { x.OrderId, x.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_OrderLogs_OrderId_CreatedAt");

        modelBuilder.Entity<OrderItem>()
            .HasIndex(x => x.OrderId)
            .HasDatabaseName("IX_OrderItems_OrderId");

        modelBuilder.Entity<ProductImage>()
            .HasIndex(x => x.ProductId);

        modelBuilder.Entity<OrderItem>()
            .HasIndex(x => x.ProductId)
            .HasDatabaseName("IX_OrderItems_ProductId");

        modelBuilder.Entity<OrderCompletionPaymentAdjustmentRequest>()
            .Property(x => x.OriginalCompletionPaymentAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<OrderCompletionPaymentAdjustmentRequest>()
            .Property(x => x.RequestedCompletionPaymentAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<OrderCompletionPaymentAdjustmentRequest>()
            .Property(x => x.Status)
            .HasMaxLength(20);

        modelBuilder.Entity<OrderCompletionPaymentAdjustmentRequest>()
            .HasIndex(x => x.OrderId);

        modelBuilder.Entity<CashTransaction>()
            .Property(x => x.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CashTransaction>()
            .HasIndex(x => new { x.TransactionDate, x.Id })
            .IsDescending(true, true)
            .HasDatabaseName("IX_CashTransactions_TransactionDate_Id");

        modelBuilder.Entity<CashTransaction>()
            .HasIndex(x => new { x.Type, x.TransactionDate })
            .IsDescending(false, true)
            .HasDatabaseName("IX_CashTransactions_Type_TransactionDate");

        modelBuilder.Entity<PushSubscription>()
            .HasIndex(x => x.Endpoint)
            .IsUnique();

        modelBuilder.Entity<PushSubscription>()
            .HasIndex(x => x.UserId);

        modelBuilder.Entity<PushSubscription>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Attendance>()
            .HasIndex(x => new { x.EmployeeId, x.WorkDate })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        modelBuilder.Entity<Attendance>()
            .HasIndex(x => new { x.WorkDate, x.Id })
            .IsDescending(true, true)
            .HasFilter("\"IsDeleted\" = FALSE")
            .HasDatabaseName("IX_Attendances_WorkDate_Active");

        modelBuilder.Entity<Attendance>()
            .HasIndex(x => x.EmployeeId)
            .HasFilter("\"IsDeleted\" = FALSE")
            .HasDatabaseName("IX_Attendances_EmployeeId_Active");

        modelBuilder.Entity<Attendance>()
            .HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        var greetingCard = modelBuilder.Entity<GreetingCard>();
        greetingCard.Property(x => x.PublicToken).HasMaxLength(64);
        greetingCard.Property(x => x.SenderName).HasMaxLength(120).IsRequired();
        greetingCard.Property(x => x.RecipientName).HasMaxLength(120).IsRequired();
        greetingCard.Property(x => x.ThemeKey).HasMaxLength(30).IsRequired();
        greetingCard.Property(x => x.MusicUrl).HasMaxLength(1000);
        greetingCard.Property(x => x.ImageUrl);
        greetingCard.Property(x => x.ImageThumbnailUrl);
        greetingCard.Property(x => x.Status).HasMaxLength(20).IsRequired();
        greetingCard.HasIndex(x => x.PublicToken).IsUnique().HasDatabaseName("IX_GreetingCards_PublicToken");
        greetingCard.HasIndex(x => new { x.Status, x.CreatedAtUtc })
            .IsDescending(false, true)
            .HasDatabaseName("IX_GreetingCards_Status_CreatedAtUtc");
        greetingCard.HasIndex(x => x.OrderId).HasDatabaseName("IX_GreetingCards_OrderId");
        greetingCard.HasOne<Order>()
            .WithMany()
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
