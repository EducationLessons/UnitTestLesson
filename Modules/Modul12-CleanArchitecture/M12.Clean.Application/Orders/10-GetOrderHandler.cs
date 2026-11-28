using M12.Clean.Application.Abstractions;
using M12.Clean.Application.Common;

namespace M12.Clean.Application.Orders;

public sealed class GetOrderHandler(IOrderRepository orders)
{
    public async Task<OrderResponse> HandleAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken)
                    ?? throw new NotFoundException($"Sipariş bulunamadı: {orderId}");
        return OrderResponse.From(order);
    }
}
