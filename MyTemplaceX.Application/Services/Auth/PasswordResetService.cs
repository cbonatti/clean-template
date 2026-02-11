using MyTemplaceX.Application.Abstractions.Email;
using MyTemplaceX.Application.Abstractions.Email.Templates;
using MyTemplaceX.Application.Abstractions.Encryptions;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths.Helpers;
using MyTemplaceX.Domain.Entities;
using MyTemplaceX.Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace MyTemplaceX.Application.Services.Auths;

public class PasswordResetService(
    IAuthRepository authRepository,
    IEmailSender emailSender,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IOptions<AuthOptions> authOptions,
    AuthLinkBuilder authLinkBuilder) : IPasswordResetService
{
    private readonly AuthOptions _authOptions = authOptions.Value;

    public async Task SendPasswordResetInstructionsAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        string normalizedEmail = email.ToLowerInvariant();
        User? user = await authRepository.GetUserByEmailAsync(normalizedEmail, cancellationToken);
        if (user == null || string.IsNullOrEmpty(user.Email))
        {
            return;
        }

        ResetPasswordRequest request = new()
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            Expires = DateTime.UtcNow.AddHours(_authOptions.PasswordResetExpiryHours),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await unitOfWork.ExecuteAsync(async () =>
        {
            await authRepository.DeleteResetPasswordRequestAsync(normalizedEmail, cancellationToken);
            await authRepository.CreateResetPasswordRequestAsync(request, cancellationToken);
        }, cancellationToken);

        string resetLink = authLinkBuilder.BuildPasswordResetLink(request.Id);
        string htmlBody = EmailTemplateBuilder.BuildPasswordResetEmailHtml(user.Name, resetLink);
        await emailSender.SendEmailAsync(normalizedEmail, "Reset password instructions", htmlBody, cancellationToken: cancellationToken);
    }

    public async Task ResetPasswordAsync(Guid requestId, string newPassword, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newPassword);

        ResetPasswordRequest? request = await authRepository.GetResetPasswordRequestByIdAsync(requestId, cancellationToken);
        if (request == null)
        {
            throw new NotFoundException("Reset password request not found.");
        }

        if (DateTime.UtcNow > request.Expires)
        {
            throw new InvalidOperationException("Reset password request has expired.");
        }

        User? user = await authRepository.GetUserByEmailAsync(request.Email, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException("User not found.");
        }

        PasswordValidator.Validate(newPassword, _authOptions.MinimumPasswordLength);

        user.Password = passwordHasher.Hash(newPassword, _authOptions.BcryptSaltLength);

        await unitOfWork.ExecuteAsync(async () =>
        {
            await authRepository.UpdateUserAsync(user, cancellationToken);
            await authRepository.ExpireResetPasswordRequestAsync(requestId, cancellationToken);
        }, cancellationToken);
    }
}
