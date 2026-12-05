using Capstone.Identity.API.Auth;
using Capstone.Identity.API.Common;
using Capstone.Identity.API.Config;
using Capstone.Identity.API.Dtos.Auth;
using Capstone.Identity.API.Dtos.Request;
using Capstone.Identity.API.Mail;
using Capstone.Identity.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;
using System.Text;


namespace Capstone.Identity.API.Services
{
    public class AuthService : IAuthService
    {
        private const string InvalidCredentials = "Invalid email or password.";
        private const string ActivationLink = "http://knightschool-dev.duckdns.org/reset-password";
        private string FrontEndBaseUrl { get; init; }
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IApplicationUserService _applicationUserService;
        private readonly ITokenService _tokenService;
        private readonly ILogger<AuthService> _logger;
        private readonly Capstone.Identity.API.Mail.IEmailSender _emailSender;
        private readonly IOptions<EmailOptions> _emailOptions;
        private IConfiguration _config;
        private EmailTemplates _emailTemplates;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IApplicationUserService applicationUserService,
            ITokenService tokenService,
            ILogger<AuthService> logger,
            IOptions<EmailOptions> emailOptions,
            IEmailSender emailSender,
            IServiceProvider provider,
            EmailTemplates templates)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _applicationUserService = applicationUserService;
            _tokenService = tokenService;
            _logger = logger;
            _emailOptions = emailOptions;
            _emailSender = emailSender;
            _config = provider.GetRequiredService<IConfiguration>();
            FrontEndBaseUrl = _config["App:FrontEndBaseUrl"];
            _emailTemplates = templates;
        }

        //public async Task<Result<AuthResult>> RegisterAsync(RegisterRequestDto request)
        //{
        //    var createResult = await _applicationUserService.CreateUserWithProfileAsync(
        //        request.Email, request.Password, request.FirstName, request.LastName);

        //    if (!createResult.Succeeded)
        //    {
        //        return Result<AuthResult>.Failure(createResult.Error!, createResult.ErrorType);
        //    }

        //    var user = createResult.Data!;
        //    _logger.LogInformation("User {UserId} registered.", user.Id);

        //    return await IssueAuthResultAsync(user);
        //}

        // Refactored from original
        // With the inclusion of email functionality, the registration flow has changed
        public async Task<Result<bool>> RegisterAsync(RegisterRequestDto request)
        {
            var registrantEmail = request.Email.Trim();
            var registrantPassword = request.Password;
            var firstName = request.FirstName.Trim();
            var lastName = request.LastName.Trim();

            // Check for existing account based on email provided
            var accountResult = await _userManager.FindByEmailAsync(registrantEmail);

            // no account exists at all
            if (accountResult == null)
            {
                var isValidPassword = await ValidatePasswordInput(request);

                if (!isValidPassword.Succeeded)
                {
                    _logger.LogInformation("Password provided does not meet the password requirements.");
                    return Result<bool>.Failure(isValidPassword.Error, isValidPassword.ErrorType);
                }

                var createResult = await _applicationUserService.CreateUserWithProfileAsync(registrantEmail, registrantPassword, firstName, lastName);

                if (createResult.Succeeded != true)
                {
                    _logger.LogWarning("Failed to create the user account or the profile.");
                    return Result<bool>.Failure(createResult.Error, createResult.ErrorType);
                }

                var user = createResult.Data;

                // Send email confirmation
                //var confirmationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                //var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(confirmationToken));

                //var confirmationLink = $"{FrontEndBaseUrl}/confirm-email?userId={user.Id}&token={encodedToken}";
                //var confirmationEmailTemplate = _emailTemplates.ConfirmEmailTemplate(firstName, confirmationLink);
                //var smtpSender = new EmailSender(_emailOptions);

                await SendConfirmationEmailAsync(user, firstName);

                return Result<bool>.Success(true);
            }

            // placeholder account exists - email but no password - AccountStatus = PendingActivation
            // Sends account registration email from EmailTemplates.RegisterForAccountTemplate
            if (accountResult != null && accountResult.PasswordHash == null)
            {
                var isValidPassword = await ValidatePasswordInput(request);

                if (!isValidPassword.Succeeded)
                {
                    _logger.LogInformation("Password provided does not meet the password requirements.");
                    return Result<bool>.Failure(isValidPassword.Error, isValidPassword.ErrorType);
                }

                var user = accountResult;

                // Email template - automatically fills email fields with relevant data
                //var passwordResetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                //var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(passwordResetToken));

                //var activationLink = $"{FrontEndBaseUrl}/reset-password?email={registrantEmail}&token={encodedToken}";
                //var registrationEmailTemplate = _emailTemplates.AccountActivationTemplate(accountResult.FirstName, activationLink);


                //await _emailSender.SendEmailAsync(registrantEmail, registrationEmailTemplate.Subject, registrationEmailTemplate.HtmlBody, registrationEmailTemplate.TextBody);

                await SendPasswordLinkEmailAsync(user, true);
                return Result<bool>.Success(true);
            }

            // Account exists - email and password but unconfirmed email address
            // Password overide to new value provided (even if the same)
            // Email confirmation needs to be sent
            if (accountResult != null && 
                accountResult.PasswordHash != null &&
                accountResult.EmailConfirmed == false)
            {
                var isValidPassword = await ValidatePasswordInput(request);

                if (!isValidPassword.Succeeded)
                {
                    _logger.LogInformation("Password provided does not meet the password requirements.");
                    return Result<bool>.Failure(isValidPassword.Error, isValidPassword.ErrorType);
                }

                var user = accountResult;

                // Update names - keep all data current and fresh
                user.FirstName = firstName;
                user.LastName = lastName;

                var passwordRemoveResult = await _userManager.RemovePasswordAsync(accountResult);
                if (!passwordRemoveResult.Succeeded)
                {
                    _logger.LogInformation("Failed to remove user password for reset operation. No changes made.");
                    return Result<bool>.Failure("Failed to update the password value. Please try again.", ResultErrorType.Unexpected);
                }

                var passwordAddResult = await _userManager.AddPasswordAsync(accountResult, request.Password);
                if (!passwordAddResult.Succeeded)
                {
                    _logger.LogInformation("Failed to add user password for add operation. No changes made.");
                    return Result<bool>.Failure("Failed to update the password value. Please try again.", ResultErrorType.Unexpected);
                }

                // Send email confirmation
                //var confirmationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                //var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(confirmationToken));

                //var confirmationLink = $"{FrontEndBaseUrl}/confirm-email?userId={user.Id}&token={encodedToken}";

                //var confirmationEmailTemplate = _emailTemplates.ConfirmEmailTemplate(firstName, confirmationLink);

                await SendConfirmationEmailAsync(user, firstName);

                return Result<bool>.Success(true);
            }

            if (accountResult != null &&
                accountResult.PasswordHash != null &&
                accountResult.EmailConfirmed == true)
            {
                return Result<bool>.Failure("The email address provided is already in use. Please use 'Forgot Password' if you need to restore access to your account.", ResultErrorType.Conflict);
            }

            return Result<bool>.Success(true);
        }

        public async Task<Result<AuthResult>> LoginAsync(LoginRequestDto request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user is null)
            {
                _logger.LogWarning("Login failed: no account matches the provided email.");
                return Result<AuthResult>.Failure(InvalidCredentials, ResultErrorType.Unauthorized);
            }

            var signInResult = await _signInManager.CheckPasswordSignInAsync(
                user, request.Password, lockoutOnFailure: true);

            if (signInResult.IsLockedOut)
            {
                _logger.LogWarning("Login blocked: user {UserId} is locked out.", user.Id);
                return Result<AuthResult>.Failure(
                    "This account is temporarily locked after too many failed attempts. Please try again in a few minutes.",
                    ResultErrorType.Unauthorized);
            }

            if (signInResult.IsNotAllowed)
            {
                // IsNotAllowed is decided BEFORE the password is checked, so only reveal
                // "unconfirmed" when the password is actually correct
                var passwordCorrect = await _userManager.CheckPasswordAsync(user, request.Password);

                if (!passwordCorrect)
                {
                    await _userManager.AccessFailedAsync(user);
                    _logger.LogWarning("Login failed: incorrect password for unconfirmed user {UserId}.", user.Id);
                    return Result<AuthResult>.Failure(InvalidCredentials, ResultErrorType.Unauthorized);
                }

                _logger.LogInformation("Login blocked: user {UserId} has not confirmed their email.", user.Id);
                return Result<AuthResult>.Failure(
                    "Please confirm your email address before logging in. Check your inbox, or request a new confirmation email.",
                    ResultErrorType.Unauthorized);
            }

            if (!signInResult.Succeeded)
            {
                _logger.LogWarning("Login failed: incorrect password for user {UserId}.", user.Id);
                return Result<AuthResult>.Failure(InvalidCredentials, ResultErrorType.Unauthorized);
            }

            _logger.LogInformation("User {UserId} logged in.", user.Id);

            return await IssueAuthResultAsync(user);
        }

        private async Task<Result<AuthResult>> IssueAuthResultAsync(ApplicationUser user)
        {
            var currentUser = await _applicationUserService.GetCurrentUserAsync(user.Id);
            if (!currentUser.Succeeded)
            {
                return Result<AuthResult>.Failure(currentUser.Error!, currentUser.ErrorType);
            }

            var token = await _tokenService.GenerateTokenAsync(user);

            return Result<AuthResult>.Success(new AuthResult(currentUser.Data!, token));
        }

        public async Task<Result<CurrentUserResponseDto>> GetCurrentUserAsync(Guid userId)
        {
            var result = await _applicationUserService.GetCurrentUserAsync(userId);

            if (!result.Succeeded && result.ErrorType == ResultErrorType.NotFound)
            {
                _logger.LogWarning(
                    "Valid token presented for user {UserId}, but the user no longer exists.", userId);

                return Result<CurrentUserResponseDto>.Failure(
                    "Your session is no longer valid. Please log in again.", ResultErrorType.Unauthorized);
            }

            return result;
        }

        public async Task<Result<bool>> ConfirmEmailAsync(EmailConfirmRequestDto request)
        {
            Guid userId = request.AppUserId!.Value;
            string token = request.Token;

            var genericReturnMsg = "Token is invalid or has expired.";

            var user = await _userManager.FindByIdAsync(Convert.ToString(userId)!);

            if (user == null)
            {
                _logger.LogInformation($"User {userId} does not exist.");
                return Result<bool>.Failure(genericReturnMsg, ResultErrorType.Validation);
            }

            if (user.EmailConfirmed == true)
            {
                _logger.LogInformation($"User {userId} already exists. No changes were made.");
                return Result<bool>.Success(true);
            }

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                _logger.LogInformation("Malformed confirmation token for user {UserId}.", userId);
                return Result<bool>.Failure(genericReturnMsg, ResultErrorType.Validation);
            }

            var confirmationResult = await _userManager.ConfirmEmailAsync(user, decodedToken);

            var confirmationSucceeded = confirmationResult.Succeeded;

            if (!confirmationSucceeded)
            {
                _logger.LogInformation("Failed to confirm email for user: {UserId}.", userId);
                return Result<bool>.Failure(genericReturnMsg, ResultErrorType.Validation);
            }

            _logger.LogInformation("Email confirmed for {UserId}.", userId);
            return Result<bool>.Success(true);
        }

        public async Task<Result<bool>> ResendConfirmationAsync(EmailOnlyRequestDto request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email.Trim());

            // Only accounts that registered with a password and haven't confirmed yet.
            // Everyone else gets the same response, with no email sent.
            if (user is not null && user.PasswordHash is not null && !user.EmailConfirmed)
            {
                await SendConfirmationEmailAsync(user, user.FirstName);
                _logger.LogInformation("Confirmation email resent for user {UserId}.", user.Id);
            }

            return Result<bool>.Success(true);
        }

        public async Task<Result<bool>> ForgotPasswordAsync(EmailOnlyRequestDto request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email.Trim());

            if (user is null || string.IsNullOrWhiteSpace(user.Email))
            {
                _logger.LogInformation("Password reset requested for an email with no account.");
                return Result<bool>.Success(true);
            }

            // A placeholder has no password yet: setting one through this link activates it
            var isPlaceholder = user.PasswordHash is null;
            await SendPasswordLinkEmailAsync(user, isActivation: isPlaceholder);

            _logger.LogInformation("Password link sent for user {UserId} (activation: {IsActivation}).", user.Id, isPlaceholder);
            return Result<bool>.Success(true);
        }

        public async Task<Result<bool>> ResetPasswordAsync(ResetPasswordRequestDto request)
        {
            const string invalidLink = "This link is invalid or has expired. Please request a new one.";

            var user = await _userManager.FindByEmailAsync(request.Email.Trim());
            if (user is null)
            {
                return Result<bool>.Failure(invalidLink, ResultErrorType.Validation);
            }

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
            }
            catch (FormatException)
            {
                _logger.LogInformation("Malformed reset token for user {UserId}.", user.Id);
                return Result<bool>.Failure(invalidLink, ResultErrorType.Validation);
            }

            // Do NOT trim the password
            var resetResult = await _userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);

            if (!resetResult.Succeeded)
            {
                // An invalid or expired token, versus a password that breaks the rules
                if (resetResult.Errors.Any(e => e.Code == "InvalidToken"))
                {
                    _logger.LogInformation("Invalid or expired reset token for user {UserId}.", user.Id);
                    return Result<bool>.Failure(invalidLink, ResultErrorType.Validation);
                }

                var message = string.Join(" ", resetResult.Errors.Select(e => e.Description));
                return Result<bool>.Failure(message, ResultErrorType.Validation);
            }

            // Clicking the emailed link proves they own the address. Also clear any lockout.
            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);

            _logger.LogInformation("Password set via emailed link for user {UserId}.", user.Id);
            return Result<bool>.Success(true);
        }

        // Helper Methods
        private async Task<Result<bool>> ValidatePasswordInput(RegisterRequestDto request)
        {
            var validator = new PasswordValidator<ApplicationUser>();
            var isValidPassword = await validator.ValidateAsync(_userManager, null, request.Password);

            if (isValidPassword.Errors.Count() > 0)
            {
                var message = string.Join(" ", isValidPassword.Errors.Select(e => e.Description));
                return Result<bool>.Failure(message, ResultErrorType.Validation);
            }

            return Result<bool>.Success(true);
        }

        private async Task SendConfirmationEmailAsync(ApplicationUser user, string firstName)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = $"{FrontEndBaseUrl}/confirm-email?userId={user.Id}&token={encodedToken}";

            var content = _emailTemplates.ConfirmEmailTemplate(firstName, link);
            await _emailSender.SendEmailAsync(user.Email!, content.Subject, content.HtmlBody, content.TextBody);
        }

        // Used for placeholder activation AND forgot-password: both set a password with a reset token
        private async Task SendPasswordLinkEmailAsync(ApplicationUser user, bool isActivation)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = $"{FrontEndBaseUrl}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

            EmailContent content;
            if (isActivation)
            {
                content = _emailTemplates.AccountActivationTemplate(user.FirstName, link);
            }
            else
            {
                content = _emailTemplates.PasswordResetTemplate(user.FirstName, link);
            }

            await _emailSender.SendEmailAsync(user.Email!, content.Subject, content.HtmlBody, content.TextBody);
        }
    }
}
