using System.Text;
using GenericHostLifecycleAndWorkers.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GenericHostLifecycleAndWorkers;

// ============================================================================
// ПРОЄКТ 01: Що таке Generic Host? (3 головні можливості з коробки)
// ============================================================================
// Generic Host бере на себе всю базову інфраструктуру застосунку й одразу дає:
//   1. Життєвий цикл + DI (Lifetime) — керування запуском/зупинкою та часом життя
//      сервісів (Transient, Scoped, Singleton).
//   2. Конфігурація (Config)         — читання appsettings.json без перекомпіляції.
//   3. Логування (Logging)           — єдина система ILogger із рівнями (Debug, Info, Warning).
// ============================================================================

internal static class Program
{
    public static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== 01. Generic Host: DI (Transient/Scoped/Singleton) + Конфігурація + Логування ===\n");

        // КРОК 1. Створення будівельника хоста (підключає DI, конфігурацію та логування)
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

        // КРОК 2. Конфігурація: підключаємо appsettings.json поруч із .exe
        builder.Configuration.SetBasePath(AppContext.BaseDirectory);
        builder.Configuration.AddJsonFile("appsettings.json", optional: false);

        // КРОК 3. Логування: компактний консольний вивід (рівень береться з appsettings.json)
        builder.Logging.ClearProviders();
        builder.Logging.AddSimpleConsole(options =>
        {
            options.SingleLine = true;
            options.TimestampFormat = "[HH:mm:ss] ";
        });

        // КРОК 4. Реєстрація сервісів у DI-контейнері з 3 різними часами життя:
        //   • Transient — новий об'єкт при КОЖНОМУ запиті до контейнера
        //   • Scoped    — один об'єкт у межах одного Scope (кроку роботи / запиту)
        //   • Singleton — один спільний об'єкт на ВЕСЬ час роботи програми
        builder.Services.AddTransient<TransientIdService>();
        builder.Services.AddScoped<ScopedIdService>();
        builder.Services.AddSingleton<SingletonIdService>();

        // Реєструємо фонову службу, яка запустить демонстрацію
        builder.Services.AddHostedService<DemoWorker>();

        // КРОК 5. Збірка та запуск хоста (працює до StopApplication() або Ctrl+C)
        using IHost host = builder.Build();
        await host.RunAsync();

        Console.WriteLine("\n[Main] Метод host.RunAsync() завершився, усі ресурси звільнено.");
    }
}
