using AutoMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoreApp.BusinessLogic.Models;
using StoreApp.DataAccess.Entities;
using StoreApp.DataAccess.Repositories;

namespace StoreApp.BusinessLogic.Services;

/// <summary>
/// Сервіс бізнес-логіки керування каталогом товарів:
/// вибірка DTO, контроль критичних залишків та автоматичне поповнення складу.
/// </summary>
public sealed class CatalogService
{
    private readonly IProductRepository _productRepository;
    private readonly IMapper _mapper;
    private readonly StoreSettings _settings;
    private readonly ILogger<CatalogService> _logger;

    public CatalogService(
        IProductRepository productRepository,
        IMapper mapper,
        IOptions<StoreSettings> options,
        ILogger<CatalogService> logger)
    {
        _productRepository = productRepository;
        _mapper = mapper;
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ProductDto>> GetCatalogAsync(CancellationToken ct = default)
    {
        IReadOnlyList<Product> products = await _productRepository.GetAllWithCategoryReadOnlyAsync(ct);
        return _mapper.Map<IReadOnlyList<ProductDto>>(products);
    }

    public async Task<IReadOnlyList<ProductDto>> GetLowStockAlertsAsync(CancellationToken ct = default)
    {
        IReadOnlyList<Product> lowStock = await _productRepository.GetLowStockProductsReadOnlyAsync(ct);
        return _mapper.Map<IReadOnlyList<ProductDto>>(lowStock);
    }

    /// <summary>
    /// Автоматично поповнює складські залишки для позицій, що впали нижче порогу <see cref="Product.ReorderLevel"/>.
    /// </summary>
    public async Task<int> ReplenishLowStockProductsAsync(CancellationToken ct = default)
    {
        IReadOnlyList<Product> lowStockPreview = await _productRepository.GetLowStockProductsReadOnlyAsync(ct);
        if (lowStockPreview.Count == 0)
        {
            return 0;
        }

        IReadOnlyList<Product> trackedProducts = await _productRepository.GetBySkusTrackedAsync(
            lowStockPreview.Select(p => p.Sku), ct);

        foreach (Product product in trackedProducts)
        {
            int oldQty = product.StockQuantity;
            product.StockQuantity += _settings.DefaultReplenishQuantity;

            _logger.LogInformation(
                "Поповнено склад для {Sku} ({Name}): {OldQty} -> {NewQty} од.",
                product.Sku, product.Name, oldQty, product.StockQuantity);
        }

        await _productRepository.SaveChangesAsync(ct);
        return trackedProducts.Count;
    }
}
