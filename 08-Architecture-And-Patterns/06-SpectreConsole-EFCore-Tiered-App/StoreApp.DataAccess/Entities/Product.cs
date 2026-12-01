namespace StoreApp.DataAccess.Entities;

/// <summary>
/// Сутність товару на складі магазину.
/// </summary>
public sealed class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int StockQuantity { get; set; }
    public int ReorderLevel { get; set; } = 5;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public ICollection<OrderLine> OrderLines { get; set; } = new List<OrderLine>();
}
