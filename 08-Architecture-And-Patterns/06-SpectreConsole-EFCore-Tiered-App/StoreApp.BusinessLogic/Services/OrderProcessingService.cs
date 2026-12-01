using AutoMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StoreApp.BusinessLogic.Models;
using StoreApp.DataAccess.Entities;
using StoreApp.DataAccess.Repositories;

namespace StoreApp.BusinessLogic.Services;

/// <summary>
/// Сервіс бізнес-логіки оформлення замовлень:
/// перевіряє наявність товарів, розраховує VIP-знижку згідно зі <see cref="StoreSettings"/>
/// та викликає транзакційне збереження в репозиторії.
/// </summary>
public sealed class OrderProcessingService
{
    private readonly IProductRepository _productRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IMapper _mapper;
    private readonly StoreSettings _settings;
    private readonly ILogger<OrderProcessingService> _logger;

    public OrderProcessingService(
        IProductRepository productRepository,
        IOrderRepository orderRepository,
        IMapper mapper,
        IOptions<StoreSettings> options,
        ILogger<OrderProcessingService> logger)
    {
        _productRepository = productRepository;
        _orderRepository = orderRepository;
        _mapper = mapper;
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<OrderReceiptDto> PlaceOrderAsync(
        string customerName,
        IReadOnlyList<OrderItemRequestDto> requestedItems,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new ArgumentException("Ім'я клієнта не може бути порожнім.", nameof(customerName));
        }

        if (requestedItems.Count == 0)
        {
            throw new InvalidOperationException("Замовлення має містити щонайменше одну товарну позицію.");
        }

        IReadOnlyList<Product> products = await _productRepository.GetBySkusTrackedAsync(
            requestedItems.Select(i => i.Sku), ct);

        var productsBySku = products.ToDictionary(p => p.Sku, StringComparer.OrdinalIgnoreCase);

        var orderLines = new List<OrderLine>();
        var deductions = new Dictionary<int, int>();
        decimal subtotal = 0m;

        foreach (OrderItemRequestDto req in requestedItems)
        {
            if (!productsBySku.TryGetValue(req.Sku, out Product? product))
            {
                throw new InvalidOperationException($"Товар з артикулом '{req.Sku}' не знайдено у каталозі.");
            }

            if (req.Quantity <= 0)
            {
                throw new InvalidOperationException($"Кількість для товару '{req.Sku}' має бути більшою за нуль.");
            }

            if (product.StockQuantity < req.Quantity)
            {
                throw new InvalidOperationException(
                    $"Недостатньо товару '{product.Name}' ({product.Sku}) на складі: запитано {req.Quantity}, доступно {product.StockQuantity}.");
            }

            decimal lineTotal = product.UnitPrice * req.Quantity;
            subtotal += lineTotal;

            orderLines.Add(new OrderLine
            {
                ProductId = product.Id,
                Quantity = req.Quantity,
                UnitPriceAtPurchase = product.UnitPrice
            });

            deductions[product.Id] = deductions.GetValueOrDefault(product.Id) + req.Quantity;
        }

        // Розрахунок знижки за бізнес-правилами з конфігурації StoreSettings
        decimal discount = subtotal >= _settings.VipDiscountThreshold
            ? Math.Round(subtotal * (_settings.VipDiscountPercent / 100m), 2)
            : 0m;

        decimal finalAmount = subtotal - discount;
        string orderNumber = $"ORD-{DateTime.UtcNow:yyyy}-{Random.Shared.Next(1000, 9999)}";

        var newOrder = new CustomerOrder
        {
            OrderNumber = orderNumber,
            CustomerName = customerName,
            CreatedAtUtc = DateTime.UtcNow,
            SubtotalAmount = subtotal,
            DiscountAmount = discount,
            FinalAmount = finalAmount,
            Lines = orderLines
        };

        await _orderRepository.CreateOrderInTransactionAsync(newOrder, deductions, ct);

        _logger.LogInformation(
            "Оформлено замовлення {OrderNumber} для «{CustomerName}» на суму {FinalAmount} грн (знижка: {Discount} грн).",
            orderNumber, customerName, finalAmount, discount);

        // Отримуємо збережене замовлення з навігаційними властивостями для мапінгу в квитанцію
        IReadOnlyList<CustomerOrder> allOrders = await _orderRepository.GetAllOrdersWithDetailsReadOnlyAsync(ct);
        CustomerOrder savedOrder = allOrders.First(o => o.OrderNumber == orderNumber);

        return _mapper.Map<OrderReceiptDto>(savedOrder);
    }
}
