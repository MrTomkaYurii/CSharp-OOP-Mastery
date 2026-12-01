namespace GenericHostLifecycleAndWorkers.Services;

/// <summary>
/// Сервіс із часом життя <c>Scoped</c> (AddScoped).
/// Один екземпляр на весь <c>IServiceScope</c> (наприклад, на один крок обробки або один HTTP-запит),
/// але у новому скоупі створюється новий екземпляр.
/// </summary>
public sealed class ScopedIdService
{
    public string InstanceId { get; } = Guid.NewGuid().ToString("N")[..4];
}
