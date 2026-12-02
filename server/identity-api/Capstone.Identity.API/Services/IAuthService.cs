using Capstone.Identity.API.Auth;
using Capstone.Identity.API.Common;
using Capstone.Identity.API.Dtos.Auth;
using Capstone.Identity.API.Dtos.Request;

namespace Capstone.Identity.API.Services
{
    public interface IAuthService
    {
        Task<Result<bool>> RegisterAsync(RegisterRequestDto request);
        Task<Result<AuthResult>> LoginAsync(LoginRequestDto request);
        Task<Result<CurrentUserResponseDto>> GetCurrentUserAsync(Guid userId);
        Task<Result<bool>> ConfirmEmailAsync(EmailConfirmRequestDto request);
        Task<Result<bool>> ResendConfirmationAsync(EmailOnlyRequestDto request);
        Task<Result<bool>> ForgotPasswordAsync(EmailOnlyRequestDto request);
        Task<Result<bool>> ResetPasswordAsync(ResetPasswordRequestDto request);
    }
}
