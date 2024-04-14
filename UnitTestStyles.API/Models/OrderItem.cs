namespace UnitTestStyles.API.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = default!;
        public int Count { get; set; }
        public decimal Price { get; set; }

        public int OrderId { get; set; }
    }
}