namespace GenericHostLifecycleAndWorkers.Services;

/// <summary>
/// Сервіс із часом життя <c>Transient</c> (AddTransient).
/// DI-контейнер створює НОВИЙ екземпляр при кожному зверненні.
/// </summary>
public sealed class TransientIdService
{
    public string InstanceId { get; } = Guid.NewGuid().ToString("N")[..4];
}
