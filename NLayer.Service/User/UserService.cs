using System.ComponentModel.DataAnnotations;

namespace NLayer.Service.User
{
    public class UserService(ISmsService smsService) : IUserService
    {
        public Task<bool> Signup(UserSignupRequestDto request)
        {
            // register user

            smsService.SendSms(request.Phone, "welcome to website");
            return Task.FromResult(true);
        }
    }
}