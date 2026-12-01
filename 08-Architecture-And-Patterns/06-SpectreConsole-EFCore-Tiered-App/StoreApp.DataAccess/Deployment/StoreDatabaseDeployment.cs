using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StoreApp.DataAccess.Context;

namespace StoreApp.DataAccess.Deployment;

/// <summary>
/// Окремий модуль розгортання бази даних (Database Deployment).
///
/// Відповідає за два послідовні кроки під час старту застосунку:
///   1. Застосування міграцій EF Core (<see cref="DatabaseFacade.MigrateAsync"/>) —
///      автоматично створює файл SQLite та таблиці або оновлює схему до останньої версії.
///   2. Початкове наповнення даними (<see cref="StoreDatabaseSeeder"/>) —
///      додає тестовий каталог, якщо база порожня (ідемпотентна операція).
///
/// Чому <c>MigrateAsync()</c>, а не <c>EnsureCreatedAsync()</c>?
///   • <c>EnsureCreatedAsync()</c> створює БД напряму за моделлю C#, але НЕ створює таблицю
///     історії міграцій <c>__EFMigrationsHistory</c>, тому надалі БД неможливо оновлювати міграціями.
///   • <c>MigrateAsync()</c> виконує класи з папки <c>Migrations/</c> по черзі та фіксує
///     кожну застосовану міграцію в <c>__EFMigrationsHistory</c> — це стандарт для реальних проєктів.
///
/// Як додати нову міграцію після зміни сутностей (Entities):
///   dotnet ef migrations add NazvaMigratsii --project StoreApp.DataAccess
/// </summary>
public static class StoreDatabaseDeployment
{
    /// <summary>
    /// Розгортає базу даних через міграції EF Core та заповнює початкові дані.
    /// </summary>
    /// <param name="context">Контекст EF Core (<see cref="StoreDbContext"/>).</param>
    /// <param name="logger">Логер для відображення етапів розгортання та списку міграцій.</param>
    /// <param name="resetDatabase">
    /// Якщо <c>true</c>, перед міграцією видаляє старий файл БД (зручно для повторюваної демонстрації на парі).
    /// Якщо <c>false</c>, зберігає наявні дані та застосовує лише нові (pending) міграції.
    /// </param>
    /// <param name="ct">Токен скасування асинхронної операції.</param>
    public static async Task DeployAsync(
        StoreDbContext context,
        ILogger logger,
        bool resetDatabase = false,
        CancellationToken ct = default)
    {
        // КРОК 1 (опціонально): очищення БД для "чистого" демонстраційного запуску
        if (resetDatabase)
        {
            logger.LogWarning("[Розгортання БД] ResetDatabaseOnStart = true: перестворюємо файл SQLite з нуля.");
            await context.Database.EnsureDeletedAsync(ct);
        }

        // КРОК 2: перевірка, які міграції ще не застосовані до поточної БД
        string[] pendingMigrations = (await context.Database.GetPendingMigrationsAsync(ct)).ToArray();

        if (pendingMigrations.Length > 0)
        {
            logger.LogInformation(
                "[Розгортання БД] Знайдено {Count} нових міграцій: {Migrations}. Застосовуємо MigrateAsync()...",
                pendingMigrations.Length,
                string.Join(", ", pendingMigrations));

            // Створює файл БД (якщо його немає), таблицю __EFMigrationsHistory та застосовує всі нові міграції
            await context.Database.MigrateAsync(ct);

            logger.LogInformation("[Розгортання БД] Усі міграції успішно застосовано.");
        }
        else
        {
            string[] appliedMigrations = (await context.Database.GetAppliedMigrationsAsync(ct)).ToArray();
            logger.LogInformation(
                "[Розгортання БД] Схема БД актуальна. Застосовані міграції: {Migrations}",
                string.Join(", ", appliedMigrations));
        }

        // КРОК 3: початкове наповнення довідників та товарів (виконується лише для порожньої БД)
        await StoreDatabaseSeeder.SeedIfEmptyAsync(context, logger, ct);
    }
}
