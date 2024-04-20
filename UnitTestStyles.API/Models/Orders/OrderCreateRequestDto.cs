namespace UnitTestStyles.API.Models.Orders
{
    public record OrderCreateRequestDto(List<OrderItemRequestDto> OrderItem, decimal DiscountRate);

    public record OrderItemRequestDto(int ProductId, int Quantity, decimal Price);
}