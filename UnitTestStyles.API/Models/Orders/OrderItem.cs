namespace UnitTestStyles.API.Models.Orders
{
    public class OrderItem
    {
        public int Id { get; set; }


        public int ProductId { get; set; }
        public int Count { get; set; }
        public decimal Price { get; set; }

        public int OrderId { get; set; }
    }
}