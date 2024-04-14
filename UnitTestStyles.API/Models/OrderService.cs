namespace UnitTestStyles.API.Models
{
    public class OrderService(IOrderEmailService orderEmailService)
    {
        public void PlaceOrder(Order order)
        {
            //write example order logic

            orderEmailService.SendEmail();
        }
    }
}