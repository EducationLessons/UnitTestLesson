namespace UnitTestStyles.API.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string OrderCode { get; set; } = default!;

        private readonly List<OrderItem> _orderItems = new();

        public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();


        public void AddOrderItem(OrderItem orderItem)
        {
            _orderItems.Add(orderItem);
        }
    }
}