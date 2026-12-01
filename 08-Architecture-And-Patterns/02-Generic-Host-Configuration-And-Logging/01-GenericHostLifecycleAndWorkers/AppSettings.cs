namespace GenericHostLifecycleAndWorkers;

/// <summary>
/// Простий клас-модель для секції "AppSettings" із файлу appsettings.json.
/// Назви властивостей збігаються з ключами в JSON, тому .NET може автоматично
/// заповнити цей об'єкт даними з конфігурації.
/// </summary>
public sealed class AppSettings
{
    /// <summary>Назва застосунку, яка виводиться у логах.</summary>
    public string AppName { get; set; } = "Generic Host Demo";

    /// <summary>Пауза між кроками фонового воркера (у мілісекундах).</summary>
    public int TickIntervalMs { get; set; } = 1000;

    /// <summary>Скільки кроків виконає воркер перед автоматичною зупинкою хоста.</summary>
    public int TotalTicks { get; set; } = 3;
}
