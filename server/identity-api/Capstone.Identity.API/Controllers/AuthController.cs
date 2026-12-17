using Capstone.Identity.API.Auth;
using Capstone.Identity.API.Common;
using Capstone.Identity.API.Dtos.Auth;
using Capstone.Identity.API.Dtos.Request;
using Capstone.Identity.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Capstone.Identity.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IApplicationUserService _userService;

        public AuthController(IAuthService authService, IApplicationUserService userService)
        {
            _authService = authService;
            _userService = userService;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequestDto registerRequest)
        {
            var result = await _authService.RegisterAsync(registerRequest);
            if (!result.Succeeded)
            {
                return result.ToProblemResult();
            }


            return Accepted(new { message = "Check your email to finish setting up your account." });
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginRequestDto request)
        {
            var result = await _authService.LoginAsync(request);
            if (!result.Succeeded)
            {
                return result.ToProblemResult();
            }

            Response.SetAuthCookie(result.Data!.Token);
            return Ok(result.Data.User);
        }

        [HttpPost("logout")]
        [AllowAnonymous]
        public IActionResult Logout()
        {
            Response.ClearAuthCookie();
            return NoContent();
        }

        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var result = await _authService.GetCurrentUserAsync(User.GetUserId());

            if (!result.Succeeded)
            {
                if (result.ErrorType == ResultErrorType.Unauthorized)
                {
                    Response.ClearAuthCookie();
                }

                return result.ToProblemResult();
            }

            return Ok(result.Data);
        }

        [AllowAnonymous]
        [Route("confirm-email")]
        public async Task<IActionResult> ConfirmEmail(EmailConfirmRequestDto requestDto)
        {
            var result = await _authService.ConfirmEmailAsync(requestDto);

            if (!result.Succeeded)
            {
                return result.ToProblemResult();
            }

            return NoContent();
        }

        [HttpPost("resend-confirmation")]
        [AllowAnonymous]
        [EnableRateLimiting("email-sending")]
        public async Task<IActionResult> ResendConfirmation(EmailOnlyRequestDto request)
        {
            await _authService.ResendConfirmationAsync(request);
            return Accepted(new { message = "If that email has an unconfirmed account, a new link is on its way." });
        }

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        [EnableRateLimiting("email-sending")]
        public async Task<IActionResult> ForgotPassword(EmailOnlyRequestDto request)
        {
            await _authService.ForgotPasswordAsync(request);
            return Accepted(new { message = "If an account exists for that email, a link to set your password is on its way." });
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequestDto request)
        {
            var result = await _authService.ResetPasswordAsync(request);

            if (!result.Succeeded)
            {
                return result.ToProblemResult();
            }

            return NoContent();
        }
    }
}
