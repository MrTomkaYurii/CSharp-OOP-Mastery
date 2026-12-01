namespace StoreApp.BusinessLogic.Models;

/// <summary>
/// DTO картки товару для передачі у презентаційний шар (Spectre.Console UI)
/// без експонування EF-навігаційних властивостей.
/// </summary>
public sealed class ProductDto
{
    public int Id { get; init; }
    public string Sku { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int StockQuantity { get; init; }
    public int ReorderLevel { get; init; }

    public bool NeedsRestock => StockQuantity <= ReorderLevel;
    public decimal TotalInventoryValue => UnitPrice * StockQuantity;
}
