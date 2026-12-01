using Spectre.Console;

namespace StoreApp.ConsoleUI.UI;

/// <summary>
/// Форматує виконані SQL-запити EF Core (<c>RelationalEventId.CommandExecuted</c>)
/// для наочного виводу в консоль: кожен запит відділяється тонкою лінією <see cref="Rule"/>,
/// щоб послідовні запити не зливалися в один суцільний потік тексту.
/// </summary>
public static class SqlQueryConsoleLogger
{
    public static void WriteExecutedCommand(string efLogMessage)
    {
        string[] lines = efLogMessage
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (lines.Length == 0)
        {
            return;
        }

        // Знаходимо рядок із "Executed DbCommand" (містить час виконання та параметри)
        string header = lines.FirstOrDefault(l => l.Contains("Executed DbCommand", StringComparison.Ordinal))
            ?? lines[0];

        int headerIndex = Array.IndexOf(lines, header);
        string sqlBody = string.Join(" ", lines.Skip(headerIndex + 1));

        // Тонка горизонтальна лінія Rule візуально відділяє кожен SQL-запит від попереднього
        var rule = new Rule("[dim cyan]SQL[/]")
            .LeftJustified()
            .RuleStyle("dim grey");

        AnsiConsole.Write(rule);
        AnsiConsole.MarkupLine($"  [dim]{Markup.Escape(header)}[/]");

        if (!string.IsNullOrWhiteSpace(sqlBody))
        {
            AnsiConsole.MarkupLine($"  [grey]{Markup.Escape(sqlBody)}[/]");
        }

        AnsiConsole.WriteLine();
    }
}
