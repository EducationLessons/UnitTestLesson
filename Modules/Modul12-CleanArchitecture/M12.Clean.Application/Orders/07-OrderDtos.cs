using M12.Clean.Domain.Orders;

namespace M12.Clean.Application.Orders;

public sealed record OrderItem(int ProductId, int Quantity);

public sealed record PlaceOrderCommand(int CustomerId, List<OrderItem> Lines);

public sealed record OrderLineResponse(int ProductId, int Quantity, decimal UnitPrice);

public sealed record OrderResponse(
    int Id,
    int CustomerId,
    OrderStatus Status,
    decimal Subtotal,
    decimal Discount,
    decimal ShippingFee,
    decimal Total,
    List<OrderLineResponse> Lines)
{
    public static OrderResponse From(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Status,
        order.Subtotal,
        order.Discount,
        order.ShippingFee,
        order.Total,
        order.Lines.Select(l => new OrderLineResponse(l.ProductId, l.Quantity, l.UnitPrice)).ToList());
}
