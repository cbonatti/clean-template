using MyTemplaceX.Application.Auth.Commands.Login;
using MyTemplaceX.Application.Auth.Commands.Register;
using MyTemplaceX.Application.Auth.Queries.GetSession;
using MyTemplaceX.Application.Auth.Queries.Login;
using MyTemplaceX.Application.Auth.Queries.Register;

namespace MyTemplaceX.Application.Services.Auths;

public interface IAuthenticationService
{
    // Registration and Login
    Task<RegisterResult> RegisterAsync(RegisterCommand command, CancellationToken cancellationToken = default);
    Task<LoginResult> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default);
    Task LogoutAsync(string sessionToken, CancellationToken cancellationToken = default);

    // Email Verification
    Task VerifyEmailWithTokenAsync(string token, CancellationToken cancellationToken = default);
    Task VerifyEmailWithOtpAsync(string otp, CancellationToken cancellationToken = default);
    Task ResendVerificationEmailAsync(string email, CancellationToken cancellationToken = default);

    // Password Reset
    Task SendPasswordResetInstructionsAsync(string email, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(Guid requestId, string newPassword, CancellationToken cancellationToken = default);

    // Email Change
    Task RequestEmailChangeAsync(Guid userId, string newEmail, CancellationToken cancellationToken = default);
    Task ChangeEmailAsync(Guid requestId, CancellationToken cancellationToken = default);

    // Sessions
    Task<List<UserSession>> GetUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task DeleteSessionAsync(string sessionToken, CancellationToken cancellationToken = default);
}
