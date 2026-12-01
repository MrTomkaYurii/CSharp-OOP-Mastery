namespace StoreApp.DataAccess.Entities;

/// <summary>
/// Категорія товарів у каталозі магазину електроніки та комплектуючих.
/// Зв'язок 1-до-багатьох із таблицею <see cref="Product"/>.
/// </summary>
public sealed class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
