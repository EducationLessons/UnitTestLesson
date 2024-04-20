namespace UnitTestStyles.API.Models.Orders
{
    public class Order
    {
        public int Id { get; set; }
        public string OrderCode { get; set; } = default!;


        // totalPrice
        public decimal TotalPrice { get; set; }

        public List<OrderItem> OrderItems = [];
    }
}