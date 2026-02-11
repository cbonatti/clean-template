using MyTemplaceX.Application.Abstractions.Email;
using MyTemplaceX.Application.Abstractions.Email.Templates;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths.Helpers;
using MyTemplaceX.Domain.Entities;
using MyTemplaceX.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MyTemplaceX.Application.Services.Auths;

public class EmailVerificationService(
    IAuthRepository authRepository,
    IEmailSender emailSender,
    IUnitOfWork unitOfWork,
    IOptions<AuthOptions> authOptions,
    AuthLinkBuilder authLinkBuilder,
    ILogger<EmailVerificationService> logger) : IEmailVerificationService
{
    private readonly AuthOptions _authOptions = authOptions.Value;

    public async Task VerifyEmailWithTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        VerificationToken? verificationToken = await authRepository.GetVerificationTokenAsync(token, cancellationToken);
        if (verificationToken == null)
        {
            throw new NotFoundException("Verification token not found.");
        }

        await VerifyEmailWithVerificationTokenAsync(verificationToken, "Verification token has expired.", cancellationToken);
    }

    public async Task VerifyEmailWithOtpAsync(string otp, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(otp);

        string hashedOtp = OtpHelper.HashOtp(otp, _authOptions.AuthSecret ?? throw new InvalidOperationException("AUTH_SECRET not configured."));
        VerificationToken? verificationToken = await authRepository.GetVerificationTokenAsync(hashedOtp, cancellationToken);
        if (verificationToken == null)
        {
            throw new NotFoundException("Invalid verification code.");
        }

        await VerifyEmailWithVerificationTokenAsync(verificationToken, "Verification code has expired.", cancellationToken);
    }

    public async Task ResendVerificationEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        string normalizedEmail = email.ToLowerInvariant();
        User? user = await authRepository.GetUserByEmailAsync(normalizedEmail, cancellationToken);
        if (user == null || user.EmailVerified.HasValue || string.IsNullOrEmpty(user.Email))
        {
            return;
        }

        await SendVerificationEmailAsync(normalizedEmail, user.Name, cancellationToken);
    }

    public async Task SendVerificationEmailAsync(string email, string userName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        string normalizedEmail = email.ToLowerInvariant();
        (string otp, string hashedOtp) = await CreateOtpTokensAsync(normalizedEmail, cancellationToken);
        string verificationLink = authLinkBuilder.BuildVerificationLink(hashedOtp);
        string htmlBody = EmailTemplateBuilder.BuildVerificationEmailHtml(userName, otp, verificationLink);
        await emailSender.SendEmailAsync(normalizedEmail, "Verify email address", htmlBody, cancellationToken: cancellationToken);
    }

    private async Task VerifyEmailWithVerificationTokenAsync(
        VerificationToken verificationToken,
        string expiredMessage,
        CancellationToken cancellationToken)
    {
        User? user = await authRepository.GetUserByEmailAsync(verificationToken.Identifier, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException("User not found.");
        }

        if (user.EmailVerified.HasValue)
        {
            return;
        }

        if (DateTime.UtcNow > verificationToken.Expires)
        {
            throw new InvalidOperationException(expiredMessage);
        }

        user.EmailVerified = DateTime.UtcNow;
        await unitOfWork.ExecuteAsync(async () =>
        {
            await authRepository.UpdateUserAsync(user, cancellationToken);
            await authRepository.ExpireVerificationTokenAsync(verificationToken.Identifier, cancellationToken);
            await authRepository.DeleteResetPasswordRequestAsync(verificationToken.Identifier, cancellationToken);
            await authRepository.DeleteChangeEmailRequestAsync(verificationToken.Identifier, cancellationToken);
        }, cancellationToken);

        try
        {
            string? baseUrl = _authOptions.FrontendUrl ?? _authOptions.NextPublicAppUrl;
            string getStartedLink = !string.IsNullOrWhiteSpace(baseUrl) ? $"{baseUrl.TrimEnd('/')}/organizations" : "#";
            string htmlBody = EmailTemplateBuilder.BuildWelcomeEmailHtml(user.Name, getStartedLink, _authOptions.AppName);
            await emailSender.SendEmailAsync(user.Email!, $"Welcome to {_authOptions.AppName}", htmlBody, cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send welcome email to {Email}", user.Email);
        }
    }

    private async Task<(string otp, string hashedOtp)> CreateOtpTokensAsync(string email, CancellationToken cancellationToken)
    {
        string otp = OtpHelper.GenerateOtp(3);
        string hashedOtp = OtpHelper.HashOtp(otp, _authOptions.AuthSecret ?? throw new InvalidOperationException("AUTH_SECRET not configured."));

        VerificationToken token = new()
        {
            Identifier = email,
            Token = hashedOtp,
            Expires = DateTime.UtcNow.AddHours(_authOptions.EmailVerificationExpiryHours)
        };

        await authRepository.CreateVerificationTokenAsync(token, cancellationToken);

        return (otp, hashedOtp);
    }
}
