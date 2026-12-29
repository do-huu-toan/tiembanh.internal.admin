using FlowerShop.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<MaterialBalance> MaterialBalances => Set<MaterialBalance>();
    public DbSet<ProductMaterial> ProductMaterials => Set<ProductMaterial>();
    public DbSet<OrderMaterial> OrderMaterials => Set<OrderMaterial>();
    public DbSet<InventoryDocument> InventoryDocuments => Set<InventoryDocument>();
    public DbSet<InventoryDocumentLine> InventoryDocumentLines => Set<InventoryDocumentLine>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderImage> OrderImages => Set<OrderImage>();
    public DbSet<OrderCompletionPaymentAdjustmentRequest> OrderCompletionPaymentAdjustmentRequests => Set<OrderCompletionPaymentAdjustmentRequest>();
    public DbSet<CashTransaction> CashTransactions => Set<CashTransaction>();
    public DbSet<CashTransactionTag> CashTransactionTags => Set<CashTransactionTag>();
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

        modelBuilder.Entity<Material>().Property(x => x.Code).HasMaxLength(64);
        modelBuilder.Entity<Material>().Property(x => x.Name).HasMaxLength(160);
        modelBuilder.Entity<Material>().Property(x => x.Category).HasMaxLength(80);
        modelBuilder.Entity<Material>().Property(x => x.Unit).HasMaxLength(30);
        modelBuilder.Entity<Material>().Property(x => x.MinStock).HasPrecision(18, 3);
        modelBuilder.Entity<Material>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Material>().HasIndex(x => new { x.IsActive, x.Name });

        modelBuilder.Entity<MaterialBalance>().HasKey(x => x.MaterialId);
        modelBuilder.Entity<MaterialBalance>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_MaterialBalances_NonNegative",
                "\"OnHand\" >= 0 AND \"Reserved\" >= 0"));
        modelBuilder.Entity<MaterialBalance>().Property(x => x.OnHand).HasPrecision(18, 3);
        modelBuilder.Entity<MaterialBalance>().Property(x => x.Reserved).HasPrecision(18, 3);
        modelBuilder.Entity<MaterialBalance>()
            .HasOne(x => x.Material)
            .WithOne(x => x!.Balance)
            .HasForeignKey<MaterialBalance>(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProductMaterial>().HasKey(x => new { x.ProductId, x.MaterialId });
        modelBuilder.Entity<ProductMaterial>().Property(x => x.Quantity).HasPrecision(18, 3);
        modelBuilder.Entity<ProductMaterial>()
            .HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ProductMaterial>()
            .HasOne(x => x.Material)
            .WithMany()
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ProductMaterial>().HasIndex(x => x.MaterialId);

        modelBuilder.Entity<OrderMaterial>().HasKey(x => new { x.OrderId, x.MaterialId });
        modelBuilder.Entity<OrderMaterial>().Property(x => x.Quantity).HasPrecision(18, 3);
        modelBuilder.Entity<OrderMaterial>()
            .HasOne(x => x.Order)
            .WithMany()
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<OrderMaterial>()
            .HasOne(x => x.Material)
            .WithMany()
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<OrderMaterial>().HasIndex(x => new { x.MaterialId, x.IsReserved });

        modelBuilder.Entity<InventoryDocument>().Property(x => x.Type).HasMaxLength(30);
        modelBuilder.Entity<InventoryDocument>().Property(x => x.OrderCodeSnapshot).HasMaxLength(50);
        modelBuilder.Entity<InventoryDocument>().Property(x => x.SourceKey).HasMaxLength(100);
        modelBuilder.Entity<InventoryDocument>().Property(x => x.CreatedBy).HasMaxLength(120);
        modelBuilder.Entity<InventoryDocument>().HasIndex(x => x.SourceKey).IsUnique();
        modelBuilder.Entity<InventoryDocument>().HasIndex(x => x.OccurredAt).IsDescending();
        modelBuilder.Entity<InventoryDocument>()
            .HasOne(x => x.Order)
            .WithMany()
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<InventoryDocumentLine>().Property(x => x.QuantityDelta).HasPrecision(18, 3);
        modelBuilder.Entity<InventoryDocumentLine>().Property(x => x.InputQuantity).HasPrecision(18, 3);
        modelBuilder.Entity<InventoryDocumentLine>().Property(x => x.ConversionFactor).HasPrecision(18, 3);
        modelBuilder.Entity<InventoryDocumentLine>()
            .HasOne(x => x.InventoryDocument)
            .WithMany(x => x.Lines)
            .HasForeignKey(x => x.InventoryDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<InventoryDocumentLine>()
            .HasOne(x => x.Material)
            .WithMany()
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<InventoryDocumentLine>().HasIndex(x => new { x.MaterialId, x.InventoryDocumentId });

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
            .HasOne(x => x.Tag)
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<CashTransaction>()
            .HasIndex(x => new { x.TagId, x.TransactionDate })
            .HasDatabaseName("IX_CashTransactions_TagId_TransactionDate");

        modelBuilder.Entity<CashTransactionTag>()
            .Property(x => x.Type).HasMaxLength(20);

        modelBuilder.Entity<CashTransactionTag>()
            .Property(x => x.Color).HasMaxLength(7);

        modelBuilder.Entity<CashTransactionTag>()
            .Property(x => x.CreatedAt).HasColumnType("timestamp without time zone");

        modelBuilder.Entity<CashTransactionTag>()
            .HasIndex(x => new { x.Type, x.NameKey })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE")
            .HasDatabaseName("IX_CashTransactionTags_Active_Type_NameKey");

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
