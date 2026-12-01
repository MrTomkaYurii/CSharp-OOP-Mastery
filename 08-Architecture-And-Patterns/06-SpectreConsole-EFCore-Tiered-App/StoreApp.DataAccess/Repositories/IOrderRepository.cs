using StoreApp.DataAccess.Entities;

namespace StoreApp.DataAccess.Repositories;

/// <summary>
/// Контракт репозиторію замовлень із підтримкою явних транзакцій бази даних.
/// </summary>
public interface IOrderRepository
{
    Task<CustomerOrder> CreateOrderInTransactionAsync(
        CustomerOrder order,
        IReadOnlyDictionary<int, int> stockDeductions,
        CancellationToken ct = default);

    Task<IReadOnlyList<CustomerOrder>> GetAllOrdersWithDetailsReadOnlyAsync(CancellationToken ct = default);
}
