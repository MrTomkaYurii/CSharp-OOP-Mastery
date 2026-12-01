using Microsoft.EntityFrameworkCore;
using StoreApp.DataAccess.Context;
using StoreApp.DataAccess.Entities;

namespace StoreApp.DataAccess.Repositories;

/// <summary>
/// Реалізація репозиторію товарів на базі Entity Framework Core (SQLite).
/// Використовує <c>AsNoTracking()</c> для швидких операцій читання
/// та <c>Include()</c> для жадібного завантаження категорій.
/// </summary>
public sealed class ProductRepository : IProductRepository
{
    private readonly StoreDbContext _context;

    public ProductRepository(StoreDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Product>> GetAllWithCategoryReadOnlyAsync(CancellationToken ct = default)
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .OrderBy(p => p.Category.Name)
            .ThenBy(p => p.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Product>> GetLowStockProductsReadOnlyAsync(CancellationToken ct = default)
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.StockQuantity <= p.ReorderLevel)
            .OrderBy(p => p.StockQuantity)
            .ToListAsync(ct);
    }

    public async Task<Product?> GetBySkuTrackedAsync(string sku, CancellationToken ct = default)
    {
        return await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Sku == sku, ct);
    }

    public async Task<IReadOnlyList<Product>> GetBySkusTrackedAsync(IEnumerable<string> skus, CancellationToken ct = default)
    {
        string[] skuArray = skus.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return await _context.Products
            .Include(p => p.Category)
            .Where(p => skuArray.Contains(p.Sku))
            .ToListAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _context.SaveChangesAsync(ct);
}
