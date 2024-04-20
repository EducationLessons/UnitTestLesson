namespace UnitTestStyles.API.Models.Orders
{
    public interface OrderRepository
    {
        Order GetOrderById(int orderId);
        Order CreateOrder(Order order);

        //check order
        bool CheckOrder(int orderId);
    }
}