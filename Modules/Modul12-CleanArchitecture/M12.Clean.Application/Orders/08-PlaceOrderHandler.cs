using M12.Clean.Application.Abstractions;
using M12.Clean.Application.Common;
using M12.Clean.Domain.Orders;

namespace M12.Clean.Application.Orders;

/// <summary>
/// KULLANIM SENARYOSU — Sipariş ver.
/// Handler İNCE: veriyi yükler, kararı domain'e bırakır (Order.Place), kaydeder, bildirir.
/// İçinde if/hesap yok; bu yüzden iş kurallarını burada değil, Domain testlerinde doğrularız.
/// Handler'ın kendisi (yükle → kaydet → bildir akışı) integration testlerle doğrulanır.
/// </summary>
public sealed class PlaceOrderHandler(
    ICustomerRepository customers,
    IProductRepository products,
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    INotificationService notifications,
    TimeProvider timeProvider)
{
    public async Task<OrderResponse> HandleAsync(PlaceOrderCommand command, CancellationToken cancellationToken = default)
    {
        var customer = await customers.GetByIdAsync(command.CustomerId, cancellationToken)
                       ?? throw new NotFoundException($"Müşteri bulunamadı: {command.CustomerId}");

        var loaded = await products.GetByIdsAsync(command.Lines.Select(l => l.ProductId), cancellationToken);
        var items = command.Lines
            .Select(l => (loaded.SingleOrDefault(p => p.Id == l.ProductId)
                          ?? throw new NotFoundException($"Ürün bulunamadı: {l.ProductId}"), l.Quantity))
            .ToList();

        var order = Order.Place(customer, items, timeProvider.GetUtcNow());

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.SendAsync(customer.Email, $"Siparişiniz alındı. Tutar: {order.Total:N2} TL", cancellationToken);

        return OrderResponse.From(order);
    }
}
