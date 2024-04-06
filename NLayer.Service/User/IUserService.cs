using System.ComponentModel.DataAnnotations;

namespace NLayer.Service.User
{
    public interface IUserService
    {
        Task<bool> Signup(UserSignupRequestDto request);
    }
}