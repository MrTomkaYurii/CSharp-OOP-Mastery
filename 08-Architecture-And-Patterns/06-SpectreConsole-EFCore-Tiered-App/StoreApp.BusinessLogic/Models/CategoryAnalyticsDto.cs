namespace StoreApp.BusinessLogic.Models;

/// <summary>
/// Зведена аналітика за категорією для побудови діаграм BarChart та BreakdownChart у Spectre.Console.
/// </summary>
public sealed record CategoryAnalyticsDto(
    string CategoryName,
    int DistinctProductsCount,
    int TotalUnitsInStock,
    decimal InventoryValueUah,
    int UnitsSold,
    decimal RevenueUah);
