using Microsoft.EntityFrameworkCore;

namespace ES.OrderPayments.API.Database;

public class Order
{
    public string OrderId { get; set; } = null!;
    public string Status { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = null!;
}

public class ProcessedPayment
{
    public string PaymentId { get; set; } = null!;
    public string OrderId { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTimeOffset ProviderTimestampUtc { get; set; }
    public DateTimeOffset ProcessedAtUtc { get; set; }
}

public class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = null!;
    public string Content { get; set; } = null!;
    public DateTimeOffset OccurredOnUtc { get; set; }
    public DateTimeOffset? ProcessedOnUtc { get; set; }
}

public class OrderPaymentsDbContext : DbContext
{
    public OrderPaymentsDbContext(DbContextOptions<OrderPaymentsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<ProcessedPayment> ProcessedPayments => Set<ProcessedPayment>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId);
            entity.Property(e => e.OrderId).HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.Currency).HasMaxLength(3);
        });

        modelBuilder.Entity<ProcessedPayment>(entity =>
        {
            entity.HasKey(e => e.PaymentId);
            entity.Property(e => e.PaymentId).HasMaxLength(100);
            entity.HasIndex(e => e.PaymentId).IsUnique();
            entity.Property(e => e.OrderId).HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.Currency).HasMaxLength(3);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Type).HasMaxLength(250);
            entity.Property(e => e.Content);
        });

        modelBuilder.Entity<Order>().HasData(
            new Order { OrderId = "ord_1001", Status = "PendingPayment", Amount = 199.99m, Currency = "PLN" },
            new Order { OrderId = "ord_1002", Status = "PendingPayment", Amount = 49.90m, Currency = "PLN" },
            new Order { OrderId = "ord_1003", Status = "Paid", Amount = 10.00m, Currency = "PLN" }
        );
    }
}
