namespace StoreApp.BusinessLogic.Models;

/// <summary>
/// DTO оформленого замовлення для відображення квитанції в консольному інтерфейсі.
/// </summary>
public sealed class OrderReceiptDto
{
    public string OrderNumber { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public decimal SubtotalAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal FinalAmount { get; init; }

    public IReadOnlyList<OrderLineDto> Lines { get; init; } = Array.Empty<OrderLineDto>();
}
