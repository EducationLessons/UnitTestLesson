namespace NLayer.Service.User
{
    public interface ISmsService
    {
        void SendSms(string phoneNumber, string message);
    }
}