using UnitTestStyles.API.Models.Orders;

namespace UnitTestStyles.API.Models
{
    public interface IOrderEmailService
    {
        void SendEmail(Order order);
    }
}