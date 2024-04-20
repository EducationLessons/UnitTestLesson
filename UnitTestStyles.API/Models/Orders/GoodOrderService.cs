using UnitTestStyles.API.Models.Stocks;

namespace UnitTestStyles.API.Models.Orders
{
    public class GoodOrderService(
        StockRepository stockRepository,
        OrderRepository orderRepository,
        IOrderEmailService emailService)
    {
        public void CreateOrder(OrderCreateRequestDto request, List<Stock> productStockList)
        {
            var order = new GoodOrder(request);

            var stockList = stockRepository.GetStocks(order.OrderItems.Select(x => x.ProductId).ToList());


            //order.OrderItems.ForEach(orderItem =>
            //{
            //    var stock = stockList.Single(x => x.ProductId == orderItem.ProductId);

            //    if (stock.Check(orderItem.Count))
            //    {
            //        throw new Exception("Stock is not available");
            //    }
            //});

            // orderRepository.CreateOrder(order);

            //emailService.SendEmail(order);
        }
    }
}