using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NLayer.Service.User;

namespace NLayer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController(IUserService service) : ControllerBase
    {
        [HttpPost("signup")]
        public async Task<IActionResult> Signup(UserSignupRequestDto request)
        {
            await service.Signup(request);
            return Ok();
        }
    }
}