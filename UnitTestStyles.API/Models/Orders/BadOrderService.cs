using UnitTestStyles.API.Models.Stocks;

namespace UnitTestStyles.API.Models.Orders
{
    public class BadOrderService(
        OrderRepository orderRepository,
        StockRepository stockRepository,
        ILogger<BadOrderService> logger)

    {
        public bool PlaceOrder(OrderCreateRequestDto request)
        {
            var totalOrderItemQuantity = request.OrderItem.Sum(x => x.Quantity);


            // check order item count for 10
            if (totalOrderItemQuantity > 10)
            {
                throw new Exception("Order item count should be less than 10");
            }


            request.OrderItem.ForEach(orderItem =>
            {
                if (orderItem.Quantity > 2)
                {
                    throw new Exception("Order item quantity should be less than 2");
                }
            });


            if (request.DiscountRate > 20)
            {
                throw new Exception("Discount rate should be less than 20");
            }


            var totalPrice = request.OrderItem.Sum(x => x.Price * x.Quantity);

            if (totalPrice - (totalPrice * request.DiscountRate) > 5000)
            {
                throw new Exception("Total price should be less than 5000");
            }


            request.OrderItem.ForEach(orderItem =>
            {
                var hasStock = stockRepository.CheckStock(orderItem.ProductId, orderItem.Quantity);

                if (!hasStock)
                {
                    throw new Exception("Stock is not available");
                }
            });


            var order = new Order
            {
                OrderItems = request.OrderItem.Select(x => new OrderItem
                {
                    ProductId = x.ProductId,
                    Count = x.Quantity,
                    Price = x.Price
                }).ToList(),

                TotalPrice = totalPrice
            };

            orderRepository.CreateOrder(order);

            logger.LogInformation("order has created");
            // send email
            var orderEmailService = new OrderEmailService();
            logger.LogInformation("order email has been sent to user");
            orderEmailService.SendEmail(order);
            return true;
        }
    }
}