using GenericHostLifecycleAndWorkers.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GenericHostLifecycleAndWorkers;

/// <summary>
/// Фонова служба на базі <see cref="BackgroundService"/>, яка наочно демонструє:
///   1. Життєвий цикл хоста (StartAsync -> ExecuteAsync -> StopAsync) та DI-часи життя
///      (<see cref="TransientIdService"/>, <see cref="ScopedIdService"/>, <see cref="SingletonIdService"/>).
///   2. Конфігурацію (<see cref="IConfiguration"/> + <see cref="AppSettings"/> із appsettings.json).
///   3. Структуроване логування (<see cref="ILogger{TCategoryName}"/>).
/// </summary>
public sealed class DemoWorker : BackgroundService
{
    private readonly ILogger<DemoWorker> _logger;
    private readonly IConfiguration _config;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly IServiceScopeFactory _scopeFactory;

    // BackgroundService сам живе як Singleton, тому для створення Scoped-сервісів
    // на кожному кроці ми отримуємо через DI фабрику IServiceScopeFactory.
    public DemoWorker(
        ILogger<DemoWorker> logger,
        IConfiguration config,
        IHostApplicationLifetime lifetime,
        IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _config = config;
        _lifetime = lifetime;
        _scopeFactory = scopeFactory;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        // Підписуємося на 3 ключові події життєвого циклу хоста
        _lifetime.ApplicationStarted.Register(() =>
            _logger.LogInformation("[Життєвий цикл] ApplicationStarted: Хост повністю запущено!"));

        _lifetime.ApplicationStopping.Register(() =>
            _logger.LogWarning("[Життєвий цикл] ApplicationStopping: Отримано сигнал зупинки..."));

        _lifetime.ApplicationStopped.Register(() =>
            _logger.LogInformation("[Життєвий цикл] ApplicationStopped: Хост повністю зупинено."));

        _logger.LogInformation("[Життєвий цикл] StartAsync: Підготовка DemoWorker завершена.");
        return base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // --- КОНФІГУРАЦІЯ (appsettings.json -> AppSettings) ---
        AppSettings settings = _config.GetSection("AppSettings").Get<AppSettings>() ?? new AppSettings();

        _logger.LogInformation(
            "[Конфігурація] Застосунок: '{AppName}' | Кроків: {TotalTicks} | Інтервал: {IntervalMs} мс",
            settings.AppName, settings.TotalTicks, settings.TickIntervalMs);

        // Приклад рівня Debug (прихований при "Default": "Information" у appsettings.json)
        _logger.LogDebug("[Логування Debug] Цей запис з'явиться, якщо змінити LogLevel на Debug.");

        try
        {
            for (int step = 1; step <= settings.TotalTicks; step++)
            {
                await Task.Delay(settings.TickIntervalMs, stoppingToken);

                // --- ДЕМОНСТРАЦІЯ ЧАСІВ ЖИТТЯ DI (Transient / Scoped / Singleton) ---
                // На кожному кроці відкриваємо новий Scope і просимо кожен сервіс ДВІЧІ:
                using IServiceScope scope = _scopeFactory.CreateScope();
                IServiceProvider sp = scope.ServiceProvider;

                // Transient: 1-й і 2-й виклик дадуть РІЗНІ ID навіть у межах одного кроку
                var transient1 = sp.GetRequiredService<TransientIdService>();
                var transient2 = sp.GetRequiredService<TransientIdService>();

                // Scoped: 1-й і 2-й виклик дадуть ОДНАКОВИЙ ID у цьому кроці, але НОВИЙ на наступному кроці
                var scoped1 = sp.GetRequiredService<ScopedIdService>();
                var scoped2 = sp.GetRequiredService<ScopedIdService>();

                // Singleton: ОДНАКОВИЙ ID на всіх кроках до кінця роботи програми
                var singleton1 = sp.GetRequiredService<SingletonIdService>();
                var singleton2 = sp.GetRequiredService<SingletonIdService>();

                _logger.LogInformation(
                    "[Крок {Step}/{Total}] Transient: {T1} != {T2} | Scoped: {Sc1} == {Sc2} | Singleton: {Sg1} == {Sg2}",
                    step, settings.TotalTicks,
                    transient1.InstanceId, transient2.InstanceId,
                    scoped1.InstanceId, scoped2.InstanceId,
                    singleton1.InstanceId, singleton2.InstanceId);
            }

            _logger.LogInformation("[Робота] Усі кроки виконано. Надсилаємо команду StopApplication()...");
            _lifetime.StopApplication();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogWarning("[Робота] Цикл перервано достроково за сигналом stoppingToken (Ctrl+C).");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("[Життєвий цикл] StopAsync: Коректно завершуємо роботу DemoWorker...");
        await base.StopAsync(cancellationToken);
    }
}
