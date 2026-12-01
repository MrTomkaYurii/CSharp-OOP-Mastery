using Microsoft.EntityFrameworkCore;
using StoreApp.DataAccess.Entities;

namespace StoreApp.DataAccess.Context;

/// <summary>
/// Контекст бази даних SQLite для тришарового застосунку магазину.
/// Налаштовує схему таблиць, індекси та зовнішні ключі за допомогою Fluent API.
/// </summary>
public sealed class StoreDbContext : DbContext
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<CustomerOrder> CustomerOrders => Set<CustomerOrder>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    public StoreDbContext(DbContextOptions<StoreDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 1. Конфігурація Category
        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
            entity.Property(c => c.Description).HasMaxLength(300);
            entity.HasIndex(c => c.Name).IsUnique();
        });

        // 2. Конфігурація Product
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Sku).IsRequired().HasMaxLength(32);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(180);
            entity.Property(p => p.UnitPrice).HasPrecision(18, 2);

            entity.HasIndex(p => p.Sku).IsUnique();

            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 3. Конфігурація CustomerOrder
        modelBuilder.Entity<CustomerOrder>(entity =>
        {
            entity.ToTable("CustomerOrders");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.OrderNumber).IsRequired().HasMaxLength(40);
            entity.Property(o => o.CustomerName).IsRequired().HasMaxLength(150);
            entity.Property(o => o.SubtotalAmount).HasPrecision(18, 2);
            entity.Property(o => o.DiscountAmount).HasPrecision(18, 2);
            entity.Property(o => o.FinalAmount).HasPrecision(18, 2);

            entity.HasIndex(o => o.OrderNumber).IsUnique();
        });

        // 4. Конфігурація OrderLine
        modelBuilder.Entity<OrderLine>(entity =>
        {
            entity.ToTable("OrderLines");
            entity.HasKey(l => l.Id);
            entity.Property(l => l.UnitPriceAtPurchase).HasPrecision(18, 2);

            entity.HasOne(l => l.CustomerOrder)
                .WithMany(o => o.Lines)
                .HasForeignKey(l => l.CustomerOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(l => l.Product)
                .WithMany(p => p.OrderLines)
                .HasForeignKey(l => l.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
