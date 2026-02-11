namespace MyTemplaceX.Application.Services.Auths;

public interface IEmailVerificationService
{
    Task VerifyEmailWithTokenAsync(string token, CancellationToken cancellationToken = default);
    Task VerifyEmailWithOtpAsync(string otp, CancellationToken cancellationToken = default);
    Task ResendVerificationEmailAsync(string email, CancellationToken cancellationToken = default);
    Task SendVerificationEmailAsync(string email, string userName, CancellationToken cancellationToken = default);
}
