using M12.Clean.Application.Abstractions;
using M12.Clean.Application.Common;

namespace M12.Clean.Application.Orders;

/// <summary>KULLANIM SENARYOSU — Sipariş iptal. Karar Order.Cancel'da; handler yalnızca orkestre eder.</summary>
public sealed class CancelOrderHandler(
    IOrderRepository orders,
    IProductRepository products,
    ICustomerRepository customers,
    IUnitOfWork unitOfWork,
    INotificationService notifications,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken)
                    ?? throw new NotFoundException($"Sipariş bulunamadı: {orderId}");

        var orderProducts = await products.GetByIdsAsync(order.Lines.Select(l => l.ProductId), cancellationToken);

        order.Cancel(timeProvider.GetUtcNow(), orderProducts);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var customer = await customers.GetByIdAsync(order.CustomerId, cancellationToken);
        if (customer is not null)
            await notifications.SendAsync(customer.Email, $"{order.Id} numaralı siparişiniz iptal edildi.", cancellationToken);
    }
}
