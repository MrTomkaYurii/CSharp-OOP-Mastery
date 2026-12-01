using Spectre.Console;
using StoreApp.BusinessLogic.Models;

namespace StoreApp.ConsoleUI.UI;

/// <summary>
/// Простий і наочний шар візуалізації на базі бібліотеки <c>Spectre.Console</c> (<see cref="AnsiConsole"/>).
///
/// Основні ідеї Spectre.Console, показані у цьому файлі:
///   • Розмітка кольорів у стилі BBCode: <c>[bold cyan]текст[/]</c>, <c>[green]OK[/]</c>, <c>[red]Помилка[/]</c>.
///   • <see cref="Markup.Escape(string)"/> — екранує спецсимволи <c>[</c> та <c>]</c> у даних користувача,
///     щоб вони не зламали розмітку Spectre.Console.
///   • Віджети (IRenderable): <see cref="Panel"/> (рамка), <see cref="Rule"/> (лінія-розділювач),
///     <see cref="Table"/> (таблиця), <see cref="Rows"/> (вертикальний контейнер), <see cref="BarChart"/> (діаграма).
///   • <see cref="AnsiConsole.Write"/> — виводить будь-який віджет у консоль.
/// </summary>
public static class StoreConsoleRenderer
{
    /// <summary>
    /// Виводить стартовий банер у подвійній рамці (<see cref="Panel"/>).
    /// </summary>
    public static void RenderBanner(StoreSettings settings)
    {
        // Panel — це прямокутна рамка навколо тексту або іншого віджета.
        // BoxBorder.Double задає подвійну лінію рамки, Padding(2, 1) — внутрішні відступи (зліва/справа = 2, зверху/знизу = 1).
        var panel = new Panel(
            $"[bold cyan]{Markup.Escape(settings.StoreName)}[/]\n" +
            $"[grey]Шари:[/] DataAccess (EF Core SQLite) -> BusinessLogic (Services, DTO) -> ConsoleUI (Spectre.Console)\n" +
            $"[grey]VIP-знижка {settings.VipDiscountPercent}% діє від:[/] [yellow]{settings.VipDiscountThreshold:N0} грн[/]")
            .Border(BoxBorder.Double)
            .Padding(2, 1);

        AnsiConsole.Write(panel);
        AnsiConsole.WriteLine();
    }

    /// <summary>
    /// Виводить горизонтальну лінію-розділювач із заголовком кроку (<see cref="Rule"/>).
    /// </summary>
    public static void WriteStepHeader(string title)
    {
        // Rule — горизонтальна лінія на всю ширину консолі; LeftJustified() вирівнює заголовок ліворуч.
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Rule($"[bold yellow]{Markup.Escape(title)}[/]").LeftJustified().RuleStyle("yellow"));
        AnsiConsole.WriteLine();
    }

    /// <summary>
    /// Виводить тонший підзаголовок для розділення підкроків усередині одного етапу.
    /// </summary>
    public static void WriteSubHeader(string title)
    {
        AnsiConsole.Write(new Rule($"[cyan]{Markup.Escape(title)}[/]").LeftJustified().RuleStyle("dim cyan"));
    }

    /// <summary>
    /// Виводить один кольоровий рядок тексту без створення окремого віджета.
    /// </summary>
    public static void WriteSuccess(string message)
    {
        // MarkupLine — аналог Console.WriteLine, але з підтримкою кольорових тегів [green]...[/].
        AnsiConsole.MarkupLine($"[green]✔ {Markup.Escape(message)}[/]\n");
    }

    /// <summary>
    /// Малює таблицю каталогу товарів (<see cref="Table"/>).
    /// </summary>
    public static void RenderCatalogTable(IReadOnlyList<ProductDto> products)
    {
        // Table — таблиця з автоматичним вирівнюванням ширини колонок.
        // TableBorder.Rounded робить закруглені кути, AddColumns задає заголовки стовпців.
        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumns("SKU", "Товар", "Категорія", "Ціна (грн)", "Залишок", "Статус");

        foreach (ProductDto item in products)
        {
            string status = item.NeedsRestock
                ? $"[red]Закупити (<= {item.ReorderLevel})[/]"
                : "[green]OK[/]";

            // AddRow додає рядок; кількість аргументів має збігатися з кількістю колонок.
            table.AddRow(
                $"[cyan]{Markup.Escape(item.Sku)}[/]",
                Markup.Escape(item.Name),
                Markup.Escape(item.CategoryName),
                $"{item.UnitPrice:N0}",
                item.NeedsRestock ? $"[red]{item.StockQuantity}[/]" : $"{item.StockQuantity}",
                status);
        }

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
    }

    /// <summary>
    /// Малює квитанцію замовлення: поєднує текст (<see cref="Markup"/>) і таблицю (<see cref="Table"/>)
    /// всередині однієї рамки (<see cref="Panel"/>) за допомогою контейнера <see cref="Rows"/>.
    /// </summary>
    public static void RenderOrderReceipt(OrderReceiptDto receipt)
    {
        // Вкладена таблиця з мінімальною рамкою (TableBorder.Simple) для списку куплених позицій
        var table = new Table()
            .Border(TableBorder.Simple)
            .AddColumns("SKU", "Товар", "К-сть", "Ціна", "Сума");

        foreach (OrderLineDto line in receipt.Lines)
        {
            table.AddRow(
                $"[cyan]{Markup.Escape(line.ProductSku)}[/]",
                Markup.Escape(line.ProductName),
                $"{line.Quantity}",
                $"{line.UnitPriceAtPurchase:N0} грн",
                $"[bold]{line.LineTotal:N0} грн[/]");
        }

        // Markup — текстовий віджет, який можна комбінувати з іншими віджетами всередині Rows/Panel
        var summary = new Markup(
            $"[bold]Покупець:[/] {Markup.Escape(receipt.CustomerName)}\n" +
            $"Сума: {receipt.SubtotalAmount:N0} грн | " +
            $"Знижка: [green]-{receipt.DiscountAmount:N0} грн[/] | " +
            $"[bold green]До сплати: {receipt.FinalAmount:N0} грн[/]");

        // Rows розташовує кілька віджетів один під одним (спочатку підсумок, під ним — таблиця товарів).
        // Header додає заголовок прямо на верхню лінію рамки Panel.
        var panel = new Panel(new Rows(summary, table))
            .Header($"[yellow]Квитанція {Markup.Escape(receipt.OrderNumber)}[/]")
            .Border(BoxBorder.Rounded);

        AnsiConsole.Write(panel);
        AnsiConsole.WriteLine();
    }

    /// <summary>
    /// Малює горизонтальну стовпчикову діаграму виторгу за категоріями (<see cref="BarChart"/>).
    /// </summary>
    public static void RenderAnalyticsChart(IReadOnlyList<CategoryAnalyticsDto> analytics)
    {
        // Палітра стандартних кольорів Spectre.Console для різних категорій
        Color[] colors = [Color.Aqua, Color.Green, Color.Yellow, Color.Violet];

        // BarChart автоматично масштабує довжину смужок відповідно до найбільшого значення
        var chart = new BarChart()
            .Width(65)
            .Label("[bold]Виторг за категоріями (грн)[/]");

        for (int i = 0; i < analytics.Count; i++)
        {
            CategoryAnalyticsDto item = analytics[i];

            // AddItem(підпис, числове значення, колір смужки)
            chart.AddItem(item.CategoryName, (double)Math.Round(item.RevenueUah), colors[i % colors.Length]);
        }

        AnsiConsole.Write(chart);
        AnsiConsole.WriteLine();
    }
}
