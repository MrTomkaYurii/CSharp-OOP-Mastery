using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoreApp.BusinessLogic.Mapping;
using StoreApp.BusinessLogic.Models;
using StoreApp.BusinessLogic.Services;
using StoreApp.ConsoleUI.UI;
using StoreApp.DataAccess.Context;
using StoreApp.DataAccess.Deployment;
using StoreApp.DataAccess.Repositories;

namespace StoreApp.ConsoleUI;

// ============================================================================
// ПРОЄКТ 03: Презентаційний консольний шар (Generic Host + Spectre.Console)
// ============================================================================
// Composition Root — єдина точка, де збираються всі 3 шари застосунку:
//   • StoreApp.DataAccess    — EF Core SQLite, міграції, DbContext, репозиторії
//   • StoreApp.BusinessLogic — бізнес-сервіси, DTO, AutoMapper, IOptions<StoreSettings>
//   • StoreApp.ConsoleUI     — Generic Host, DI Scope та інтерфейс Spectre.Console
// ============================================================================

internal static class Program
{
    public static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        // 1. Створення Generic Host, конфігурації та логування
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        builder.Configuration.SetBasePath(AppContext.BaseDirectory);
        builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);

        builder.Logging.ClearProviders();
        builder.Logging.AddSimpleConsole(options =>
        {
            options.SingleLine = true;
            options.TimestampFormat = "[HH:mm:ss] ";
        });

        // 2. Реєстрація та валідація конфігурації StoreSettings (Options Pattern)
        builder.Services
            .AddOptions<StoreSettings>()
            .Bind(builder.Configuration.GetSection(StoreSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // 3. Реєстрація шару даних (DataAccess): DbContext SQLite, логування SQL та репозиторії
        builder.Services.AddDbContext<StoreDbContext>((sp, dbOptions) =>
        {
            StoreSettings settings = sp.GetRequiredService<IOptions<StoreSettings>>().Value;
            string dbPath = Path.Combine(AppContext.BaseDirectory, settings.DatabaseFileName);
            dbOptions.UseSqlite($"Data Source={dbPath}");

            // Якщо в appsettings.json увімкнено EnableSqlLogging = true,
            // EF Core виводитиме кожен виконаний SQL-запит у консоль.
            if (settings.EnableSqlLogging)
            {
                dbOptions
                    .LogTo(
                        SqlQueryConsoleLogger.WriteExecutedCommand,
                        [RelationalEventId.CommandExecuted],
                        LogLevel.Information)
                    // Показує реальні значення параметрів у SQL (тільки для навчання / Development!)
                    .EnableSensitiveDataLogging();
            }
        });
        builder.Services.AddScoped<IProductRepository, ProductRepository>();
        builder.Services.AddScoped<IOrderRepository, OrderRepository>();

        // 4. Реєстрація шару бізнес-логіки (BusinessLogic): AutoMapper та сервіси
        builder.Services.AddAutoMapper(typeof(StoreMappingProfile).Assembly);
        builder.Services.AddScoped<CatalogService>();
        builder.Services.AddScoped<OrderProcessingService>();
        builder.Services.AddScoped<AnalyticsService>();

        // 5. Реєстрація презентаційного шару (ConsoleUI)
        builder.Services.AddScoped<StoreConsoleDashboard>();

        // 6. Запуск хоста, розгортання БД (міграції + seeding) та демонстраційний сценарій
        using IHost host = builder.Build();
        await host.StartAsync();

        await using (AsyncServiceScope scope = host.Services.CreateAsyncScope())
        {
            StoreSettings settings = scope.ServiceProvider.GetRequiredService<IOptions<StoreSettings>>().Value;
            StoreDbContext dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
            ILogger deployLogger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("StoreApp.DataAccess.Deployment");

            // Спочатку показуємо банер, а потім чітко відокремлюємо етап розгортання БД (Крок 0)
            StoreConsoleRenderer.RenderBanner(settings);
            StoreConsoleRenderer.WriteStepHeader("Крок 0. Розгортання БД (Міграції EF Core + Seeding)");

            // Розгортання БД винесено в окремий модуль StoreDatabaseDeployment (міграції + seeding)
            await StoreDatabaseDeployment.DeployAsync(
                dbContext,
                deployLogger,
                resetDatabase: settings.ResetDatabaseOnStart);

            StoreConsoleDashboard dashboard = scope.ServiceProvider.GetRequiredService<StoreConsoleDashboard>();
            await dashboard.RunShowcaseScenarioAsync();
        }

        await host.StopAsync();
    }
}
