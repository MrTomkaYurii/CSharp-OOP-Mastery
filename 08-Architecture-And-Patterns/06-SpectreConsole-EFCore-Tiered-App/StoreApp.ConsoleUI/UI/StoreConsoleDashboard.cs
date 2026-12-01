using Microsoft.Extensions.Options;
using StoreApp.BusinessLogic.Models;
using StoreApp.BusinessLogic.Services;

namespace StoreApp.ConsoleUI.UI;

/// <summary>
/// Координатор демонстраційного сценарію в консольному інтерфейсі.
/// Працює виключно з бізнес-сервісами та DTO, не маючи прямої залежності від EF Core.
/// Усе малювання Spectre.Console винесено у <see cref="StoreConsoleRenderer"/>.
/// </summary>
public sealed class StoreConsoleDashboard
{
    private readonly CatalogService _catalogService;
    private readonly OrderProcessingService _orderService;
    private readonly AnalyticsService _analyticsService;
    private readonly StoreSettings _settings;

    public StoreConsoleDashboard(
        CatalogService catalogService,
        OrderProcessingService orderService,
        AnalyticsService analyticsService,
        IOptions<StoreSettings> options)
    {
        _catalogService = catalogService;
        _orderService = orderService;
        _analyticsService = analyticsService;
        _settings = options.Value;
    }

    public async Task RunShowcaseScenarioAsync(CancellationToken ct = default)
    {
        // КРОК 1: Каталог товарів (DTO через AutoMapper)
        StoreConsoleRenderer.WriteStepHeader("Крок 1. Початковий стан каталогу товарів");
        IReadOnlyList<ProductDto> initialCatalog = await _catalogService.GetCatalogAsync(ct);
        StoreConsoleRenderer.RenderCatalogTable(initialCatalog);

        // КРОК 2: Автоматичне поповнення критичних залишків
        StoreConsoleRenderer.WriteStepHeader("Крок 2. Поповнення товарів із низьким залишком");
        int replenishedCount = await _catalogService.ReplenishLowStockProductsAsync(ct);
        StoreConsoleRenderer.WriteSuccess(
            $"Поповнено позицій: {replenishedCount} (по +{_settings.DefaultReplenishQuantity} од.)");

        // КРОК 3: Оформлення замовлень у транзакціях SQLite
        StoreConsoleRenderer.WriteStepHeader("Крок 3. Оформлення замовлень (Transaction + VIP-знижка)");

        StoreConsoleRenderer.WriteSubHeader("Замовлення #1 — Олена Косач (Студія Дизайну)");
        OrderReceiptDto receipt1 = await _orderService.PlaceOrderAsync(
            customerName: "Олена Косач (Студія Дизайну)",
            requestedItems:
            [
                new OrderItemRequestDto("MON-4K-27", Quantity: 2),
                new OrderItemRequestDto("KBD-MECH-UA", Quantity: 2)
            ],
            ct);
        StoreConsoleRenderer.RenderOrderReceipt(receipt1);

        StoreConsoleRenderer.WriteSubHeader("Замовлення #2 — Михайло Грушевський (Аналітичний Центр)");
        OrderReceiptDto receipt2 = await _orderService.PlaceOrderAsync(
            customerName: "Михайло Грушевський (Аналітичний Центр)",
            requestedItems:
            [
                new OrderItemRequestDto("RAM-DDR5-64", Quantity: 2),
                new OrderItemRequestDto("SSD-NVME-2TB", Quantity: 2)
            ],
            ct);
        StoreConsoleRenderer.RenderOrderReceipt(receipt2);

        // КРОК 4: Аналітика продажів за категоріями
        StoreConsoleRenderer.WriteStepHeader("Крок 4. Аналітика продажів за категоріями");
        IReadOnlyList<CategoryAnalyticsDto> analytics = await _analyticsService.GetCategoryAnalyticsAsync(ct);
        StoreConsoleRenderer.RenderAnalyticsChart(analytics);
    }
}
