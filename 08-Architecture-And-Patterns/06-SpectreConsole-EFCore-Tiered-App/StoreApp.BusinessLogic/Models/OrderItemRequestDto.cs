namespace StoreApp.BusinessLogic.Models;

/// <summary>
/// Вхідний запит на одну товарну позицію у замовленні.
/// </summary>
public sealed record OrderItemRequestDto(string Sku, int Quantity);
