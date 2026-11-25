
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Models;

namespace Warehouse.Web.Data;

public class WarehouseDbContext : IdentityDbContext<IdentityUser>
{
    public WarehouseDbContext(
        DbContextOptions<WarehouseDbContext> options)
        : base(options)
    {
    }

    public DbSet<WarehouseProduct> Products => Set<WarehouseProduct>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<WarehouseOrder> Orders => Set<WarehouseOrder>();
    public DbSet<WarehouseOrderItem> OrderItems => Set<WarehouseOrderItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<OrderStockReservation> OrderStockReservations => Set<OrderStockReservation>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<OrderPayment> OrderPayments => Set<OrderPayment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Products
        builder.Entity<WarehouseProduct>(entity =>
        {
            entity.HasIndex(p => p.ClientProductId).IsUnique();
            entity.HasIndex(p => p.Sku).IsUnique();

            entity.Property(p => p.Price)
                .HasPrecision(18, 2);

            entity.Property(p => p.Name)
                .HasMaxLength(200);

            entity.Property(p => p.Sku)
                .HasMaxLength(100);
        });

        // Inventory
        builder.Entity<Inventory>(entity =>
        {
            entity.HasIndex(i => i.WarehouseProductId).IsUnique();

            entity.HasOne(i => i.WarehouseProduct)
                .WithMany()
                .HasForeignKey(i => i.WarehouseProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Orders and order items
        builder.Entity<WarehouseOrder>(entity =>
        {
            entity.HasIndex(o => o.ClientOrderId).IsUnique();

            entity.Property(o => o.Subtotal).HasPrecision(18, 2);
            entity.Property(o => o.Shipping).HasPrecision(18, 2);
            entity.Property(o => o.Tax).HasPrecision(18, 2);
            entity.Property(o => o.Total).HasPrecision(18, 2);

            entity.HasMany(o => o.Items)
                .WithOne(i => i.WarehouseOrder)
                .HasForeignKey(i => i.WarehouseOrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<WarehouseOrderItem>(entity =>
        {
            entity.Property(i => i.UnitPrice)
                .HasPrecision(18, 2);
        });

        // Order stock reservations
        builder.Entity<OrderStockReservation>(entity =>
        {
            entity.HasIndex(r => new
            {
                r.WarehouseOrderId,
                r.WarehouseProductId
            }).IsUnique();

            entity.HasOne(r => r.WarehouseOrder)
                .WithMany()
                .HasForeignKey(r => r.WarehouseOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.WarehouseProduct)
                .WithMany()
                .HasForeignKey(r => r.WarehouseProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Stock movements
        builder.Entity<StockMovement>(entity =>
        {
            entity.HasOne(m => m.WarehouseProduct)
                .WithMany()
                .HasForeignKey(m => m.WarehouseProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.WarehouseOrder)
                .WithMany()
                .HasForeignKey(m => m.WarehouseOrderId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Messaging: processed incoming messages and messages waiting to be sent
        builder.Entity<InboxMessage>(entity =>
        {
            entity.Property(m => m.Id).ValueGeneratedNever();

            entity.Property(m => m.Type).HasMaxLength(100);
            entity.Property(m => m.Outcome).HasMaxLength(50);
        });

        builder.Entity<OutboxMessage>(entity =>
        {
            entity.Property(m => m.Id).ValueGeneratedNever();

            entity.Property(m => m.Type).HasMaxLength(100);
            entity.Property(m => m.RoutingKey).HasMaxLength(120);
            entity.Property(m => m.LastError).HasMaxLength(1000);

            entity.HasIndex(m => new { m.SentAtUtc, m.CreatedAtUtc });
        });

        // Payment attempts reported by the store
        builder.Entity<OrderPayment>(entity =>
        {
            entity.HasIndex(p => p.PaymentId).IsUnique();

            entity.Property(p => p.Status).HasMaxLength(20);
            entity.Property(p => p.Currency).HasMaxLength(3);
            entity.Property(p => p.TransactionId).HasMaxLength(100);
            entity.Property(p => p.FailureReason).HasMaxLength(500);
            entity.Property(p => p.Amount).HasPrecision(18, 2);

            entity.HasOne(p => p.WarehouseOrder)
                .WithMany()
                .HasForeignKey(p => p.WarehouseOrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
