using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StoreApp.DataAccess.Context;

/// <summary>
/// Фабрика контексту для інструментів EF Core CLI (<c>dotnet ef migrations add ...</c>).
///
/// Навіщо вона потрібна?
/// Коли ви запускаєте команду створення міграції в терміналі, EF Core не запускає Program.cs,
/// а шукає клас, який реалізує <see cref="IDesignTimeDbContextFactory{TContext}"/>,
/// щоб дізнатися провайдер БД (SQLite) і створити <see cref="StoreDbContext"/>.
///
/// Приклад команди створення нової міграції:
///   dotnet ef migrations add InitialCreate --project StoreApp.DataAccess
/// </summary>
public sealed class StoreDbContextFactory : IDesignTimeDbContextFactory<StoreDbContext>
{
    public StoreDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<StoreDbContext>();
        optionsBuilder.UseSqlite("Data Source=techmastery_store_design.db");

        return new StoreDbContext(optionsBuilder.Options);
    }
}
