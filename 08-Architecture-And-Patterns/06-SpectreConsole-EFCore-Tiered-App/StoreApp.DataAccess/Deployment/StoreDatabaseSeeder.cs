using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoreApp.DataAccess.Context;
using StoreApp.DataAccess.Entities;

namespace StoreApp.DataAccess.Deployment;

/// <summary>
/// Початкове наповнення (Seeding) бази даних SQLite тестовими категоріями, товарами та замовленням.
/// Метод ідемпотентний: якщо дані вже існують у таблиці Categories, повторна вставка не виконується.
/// </summary>
public static class StoreDatabaseSeeder
{
    public static async Task SeedIfEmptyAsync(
        StoreDbContext context,
        ILogger logger,
        CancellationToken ct = default)
    {
        if (await context.Categories.AnyAsync(ct))
        {
            logger.LogInformation("[Seeding БД] База вже містить початкові дані — наповнення пропущено.");
            return;
        }

        logger.LogInformation("[Seeding БД] База порожня — додаємо початкові категорії, товари та стартове замовлення...");

        var laptops = new Category
        {
            Name = "Ноутбуки та Робочі станції",
            Description = "Професійні мобільні системи для розробників та інженерів"
        };
        var components = new Category
        {
            Name = "Комплектуючі та Накопичувачі",
            Description = "Процесори, оперативна пам'ять та швидкісні NVMe SSD"
        };
        var peripherals = new Category
        {
            Name = "Монітори та Периферія",
            Description = "Механічні клавіатури, 4K-дисплеї та ергономічні маніпулятори"
        };

        context.Categories.AddRange(laptops, components, peripherals);
        await context.SaveChangesAsync(ct);

        var p1 = new Product
        {
            Sku = "LAP-PRO-16",
            Name = "Ноутбук DevBook Pro 16 (32GB / 1TB NVMe)",
            CategoryId = laptops.Id,
            UnitPrice = 64500m,
            StockQuantity = 8,
            ReorderLevel = 3
        };
        var p2 = new Product
        {
            Sku = "LAP-AIR-14",
            Name = "Ультрабук CloudBook Air 14 (16GB / 512GB)",
            CategoryId = laptops.Id,
            UnitPrice = 42000m,
            StockQuantity = 12,
            ReorderLevel = 4
        };
        var p3 = new Product
        {
            Sku = "SSD-NVME-2TB",
            Name = "Накопичувач TurboNVMe Gen4 2TB",
            CategoryId = components.Id,
            UnitPrice = 6800m,
            StockQuantity = 25,
            ReorderLevel = 8
        };
        var p4 = new Product
        {
            Sku = "RAM-DDR5-64",
            Name = "Комплект пам'яті DDR5-6000 64GB (2x32GB)",
            CategoryId = components.Id,
            UnitPrice = 9400m,
            StockQuantity = 4, // Низький залишок (менше за ReorderLevel = 6)
            ReorderLevel = 6
        };
        var p5 = new Product
        {
            Sku = "MON-4K-27",
            Name = "Монітор UltraSharp 27\" 4K IPS USB-C",
            CategoryId = peripherals.Id,
            UnitPrice = 21500m,
            StockQuantity = 10,
            ReorderLevel = 4
        };
        var p6 = new Product
        {
            Sku = "KBD-MECH-UA",
            Name = "Механічна клавіатура Tactile Pro (UA/EN)",
            CategoryId = peripherals.Id,
            UnitPrice = 4900m,
            StockQuantity = 3, // Низький залишок (менше за ReorderLevel = 5)
            ReorderLevel = 5
        };

        context.Products.AddRange(p1, p2, p3, p4, p5, p6);
        await context.SaveChangesAsync(ct);

        var seedOrder = new CustomerOrder
        {
            OrderNumber = "ORD-2026-0001",
            CustomerName = "Іван Франко (ІТ-Лабораторія)",
            CreatedAtUtc = DateTime.UtcNow.AddDays(-2),
            SubtotalAmount = 71300m,
            DiscountAmount = 7130m,
            FinalAmount = 64170m,
            Lines = new List<OrderLine>
            {
                new() { ProductId = p1.Id, Quantity = 1, UnitPriceAtPurchase = p1.UnitPrice },
                new() { ProductId = p3.Id, Quantity = 1, UnitPriceAtPurchase = p3.UnitPrice }
            }
        };

        context.CustomerOrders.Add(seedOrder);
        await context.SaveChangesAsync(ct);

        logger.LogInformation("[Seeding БД] Початкові дані успішно збережено (3 категорії, 6 товарів, 1 замовлення).");
    }
}
