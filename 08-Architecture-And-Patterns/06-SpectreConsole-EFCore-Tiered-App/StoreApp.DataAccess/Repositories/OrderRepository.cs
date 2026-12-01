using Microsoft.EntityFrameworkCore;
using StoreApp.DataAccess.Context;
using StoreApp.DataAccess.Entities;

namespace StoreApp.DataAccess.Repositories;

/// <summary>
/// Реалізація репозиторію замовлень із гарантуванням атомарності:
/// списання залишків на складі та створення замовлення виконуються в одній транзакції.
/// </summary>
public sealed class OrderRepository : IOrderRepository
{
    private readonly StoreDbContext _context;

    public OrderRepository(StoreDbContext context)
    {
        _context = context;
    }

    public async Task<CustomerOrder> CreateOrderInTransactionAsync(
        CustomerOrder order,
        IReadOnlyDictionary<int, int> stockDeductions,
        CancellationToken ct = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);

        try
        {
            foreach ((int productId, int quantityToDeduct) in stockDeductions)
            {
                Product product = await _context.Products.FirstAsync(p => p.Id == productId, ct);
                product.StockQuantity -= quantityToDeduct;
            }

            _context.CustomerOrders.Add(order);
            await _context.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);
            return order;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<IReadOnlyList<CustomerOrder>> GetAllOrdersWithDetailsReadOnlyAsync(CancellationToken ct = default)
    {
        return await _context.CustomerOrders
            .AsNoTracking()
            .Include(o => o.Lines)
                .ThenInclude(l => l.Product)
                    .ThenInclude(p => p.Category)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync(ct);
    }
}
