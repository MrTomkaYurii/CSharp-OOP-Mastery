using StoreApp.DataAccess.Entities;

namespace StoreApp.DataAccess.Repositories;

/// <summary>
/// Контракт репозиторію товарів (Data Access Layer).
/// Ізолює бізнес-логіку від деталей роботи з EF Core.
/// </summary>
public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllWithCategoryReadOnlyAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetLowStockProductsReadOnlyAsync(CancellationToken ct = default);
    Task<Product?> GetBySkuTrackedAsync(string sku, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetBySkusTrackedAsync(IEnumerable<string> skus, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
