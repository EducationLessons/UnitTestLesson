using UnitTestStyles.API.Models.Stocks;

namespace UnitTestStyles.API.Models.Orders
{
    public class GoodOrder
    {
        public int Id { get; set; }
        public string OrderCode { get; set; } = default!;


        // totalPrice
        public decimal TotalPrice { get; set; }

        public List<GoodOrderItem> OrderItems = [];

        private GoodOrder()
        {
        }

        public GoodOrder(OrderCreateRequestDto request)
        {
            CreateOrder(request);
        }

        public GoodOrder(OrderCreateRequestDto request, List<Stock> ProductStockList)
        {
            CreateOrder(request);

            //OrderItems.ForEach(orderItem =>
            //{
            //    var stock = ProductStockList.Single(x => x.ProductId == orderItem.ProductId);

            //    if (stock.Check(orderItem.Count))
            //    {
            //        throw new Exception("Stock is not available");
            //    }

            //});

            if (OrderItems.Any(orderItem =>
                    !ProductStockList.Any(stock =>
                        stock.ProductId == orderItem.ProductId && stock.Check(orderItem.Count))))
            {
                throw new Exception("Stock is not available");
            }
        }

        //check totalOrderItemQuantity method
        private void CreateOrder(OrderCreateRequestDto request)
        {
            var totalOrderItemQuantity = request.OrderItem.Sum(x => x.Quantity);

            if (totalOrderItemQuantity > 10)
            {
                throw new Exception("Order item count should be less than 10");
            }

            if (request.OrderItem.Any(orderItem => orderItem.Quantity > 2))
            {
                throw new Exception("Order item quantity should be less than 2");
            }


            //request.OrderItem.ForEach(orderItem =>
            //{
            //    if (orderItem.Quantity > 2)
            //    {
            //        throw new Exception("Order item quantity should be less than 2");
            //    }
            //});

            if (request.DiscountRate > 20)
            {
                throw new Exception("Discount rate should be less than 20");
            }

            var totalPrice = request.OrderItem.Sum(x => x.Price * x.Quantity);

            if (totalPrice - (totalPrice * request.DiscountRate) > 5000)
            {
                throw new Exception("Total price should be less than 5000");
            }


            OrderItems = request.OrderItem.Select(x => new GoodOrderItem
            {
                ProductId = x.ProductId,
                Count = x.Quantity,
                Price = x.Price
            }).ToList();

            TotalPrice = totalPrice;
            OrderCode = Guid.NewGuid().ToString();
        }
    }


    public class GoodOrderItem
    {
        public int Id { get; set; }


        public int ProductId { get; set; }
        public int Count { get; set; }
        public decimal Price { get; set; }

        public int OrderId { get; set; }
    }
}