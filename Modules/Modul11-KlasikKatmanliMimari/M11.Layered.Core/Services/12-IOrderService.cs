using M11.Layered.Core.Dtos;

namespace M11.Layered.Core.Services;

public interface IOrderService
{
    Task<OrderDto> PlaceOrderAsync(PlaceOrderRequest request);
    Task CancelOrderAsync(int orderId);
    Task<OrderDto> GetByIdAsync(int orderId);
}
