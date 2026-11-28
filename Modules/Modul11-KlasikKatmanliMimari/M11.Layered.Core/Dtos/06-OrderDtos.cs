using M11.Layered.Core.Entities;

namespace M11.Layered.Core.Dtos;

public sealed record OrderLineRequest(int ProductId, int Quantity);

public sealed record PlaceOrderRequest(int CustomerId, List<OrderLineRequest> Lines);

public sealed record OrderLineDto(int ProductId, int Quantity, decimal UnitPrice);

public sealed record OrderDto(
    int Id,
    int CustomerId,
    OrderStatus Status,
    decimal Subtotal,
    decimal Discount,
    decimal ShippingFee,
    decimal Total,
    List<OrderLineDto> Lines);
