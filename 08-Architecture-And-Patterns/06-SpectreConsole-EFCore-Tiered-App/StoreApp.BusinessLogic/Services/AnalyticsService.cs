using StoreApp.BusinessLogic.Models;
using StoreApp.DataAccess.Entities;
using StoreApp.DataAccess.Repositories;

namespace StoreApp.BusinessLogic.Services;

/// <summary>
/// Сервіс аналітики: агрегує складські запаси та обсяги продажів у розрізі категорій.
/// </summary>
public sealed class AnalyticsService
{
    private readonly IProductRepository _productRepository;
    private readonly IOrderRepository _orderRepository;

    public AnalyticsService(
        IProductRepository productRepository,
        IOrderRepository orderRepository)
    {
        _productRepository = productRepository;
        _orderRepository = orderRepository;
    }

    public async Task<IReadOnlyList<CategoryAnalyticsDto>> GetCategoryAnalyticsAsync(CancellationToken ct = default)
    {
        IReadOnlyList<Product> products = await _productRepository.GetAllWithCategoryReadOnlyAsync(ct);
        IReadOnlyList<CustomerOrder> orders = await _orderRepository.GetAllOrdersWithDetailsReadOnlyAsync(ct);

        // Групуємо продані одиниці та виторг за категоріями (з урахуванням пропорційної знижки замовлення)
        var salesByCategory = orders
            .SelectMany(order =>
            {
                decimal ratio = order.SubtotalAmount > 0
                    ? order.FinalAmount / order.SubtotalAmount
                    : 1m;

                return order.Lines.Select(line => new
                {
                    CategoryName = line.Product.Category.Name,
                    line.Quantity,
                    EffectiveRevenue = Math.Round(line.Quantity * line.UnitPriceAtPurchase * ratio, 2)
                });
            })
            .GroupBy(x => x.CategoryName)
            .ToDictionary(
                g => g.Key,
                g => (UnitsSold: g.Sum(x => x.Quantity), Revenue: g.Sum(x => x.EffectiveRevenue)));

        return products
            .GroupBy(p => p.Category.Name)
            .Select(group =>
            {
                salesByCategory.TryGetValue(group.Key, out var sales);
                return new CategoryAnalyticsDto(
                    CategoryName: group.Key,
                    DistinctProductsCount: group.Count(),
                    TotalUnitsInStock: group.Sum(p => p.StockQuantity),
                    InventoryValueUah: group.Sum(p => p.UnitPrice * p.StockQuantity),
                    UnitsSold: sales.UnitsSold,
                    RevenueUah: sales.Revenue);
            })
            .OrderByDescending(a => a.RevenueUah)
            .ToList();
    }
}
