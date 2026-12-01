using System.ComponentModel.DataAnnotations;

namespace StoreApp.BusinessLogic.Models;

/// <summary>
/// Строго типізовані налаштування бізнес-правил магазину та параметрів БД,
/// що завантажуються з appsettings.json через <c>IOptions&lt;StoreSettings&gt;</c>.
/// </summary>
public sealed class StoreSettings
{
    public const string SectionName = "StoreSettings";

    [Required]
    public string StoreName { get; set; } = "TechMastery UA Store";

    [Required]
    public string DatabaseFileName { get; set; } = "techmastery_store.db";

    /// <summary>
    /// Якщо <c>true</c>, кожен виконаний EF Core SQL-запит виводиться у консоль.
    /// </summary>
    public bool EnableSqlLogging { get; set; } = true;

    /// <summary>
    /// Якщо <c>true</c>, при старті файл SQLite перестворюється перед застосуванням міграцій.
    /// Змініть на <c>false</c>, щоб зберігати замовлення між запусками програми.
    /// </summary>
    public bool ResetDatabaseOnStart { get; set; } = true;

    [Range(1000, 500000)]
    public decimal VipDiscountThreshold { get; set; } = 30000m;

    [Range(0, 50)]
    public decimal VipDiscountPercent { get; set; } = 10.0m;

    [Range(1, 100)]
    public int DefaultReplenishQuantity { get; set; } = 10;
}
