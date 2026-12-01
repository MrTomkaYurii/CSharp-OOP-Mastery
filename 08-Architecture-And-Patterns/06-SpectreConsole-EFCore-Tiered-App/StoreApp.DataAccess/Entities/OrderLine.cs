namespace StoreApp.DataAccess.Entities;

/// <summary>
/// Окрема позиція (рядок) у замовленні покупця із зафіксованою ціною на момент покупки.
/// </summary>
public sealed class OrderLine
{
    public int Id { get; set; }

    public int CustomerOrderId { get; set; }
    public CustomerOrder CustomerOrder { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
    public decimal UnitPriceAtPurchase { get; set; }
}
