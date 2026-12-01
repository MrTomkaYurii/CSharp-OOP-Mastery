namespace StoreApp.BusinessLogic.Models;

/// <summary>
/// DTO одного рядка у квитанції оформленого замовлення.
/// </summary>
public sealed class OrderLineDto
{
    public string ProductSku { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPriceAtPurchase { get; init; }

    public decimal LineTotal => Quantity * UnitPriceAtPurchase;
}
