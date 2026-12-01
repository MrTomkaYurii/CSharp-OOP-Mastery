namespace StoreApp.DataAccess.Entities;

/// <summary>
/// Замовлення покупця (шапка чека із підсумковими сумами та знижкою).
/// </summary>
public sealed class CustomerOrder
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }

    public ICollection<OrderLine> Lines { get; set; } = new List<OrderLine>();
}
