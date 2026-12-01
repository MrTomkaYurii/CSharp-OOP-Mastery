namespace GenericHostLifecycleAndWorkers.Services;

/// <summary>
/// Сервіс із часом життя <c>Singleton</c> (AddSingleton).
/// Створюється ОДИН раз і живе до повного завершення роботи хоста.
/// </summary>
public sealed class SingletonIdService
{
    public string InstanceId { get; } = Guid.NewGuid().ToString("N")[..4];
}
