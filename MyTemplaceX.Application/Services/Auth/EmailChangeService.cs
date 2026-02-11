using MyTemplaceX.Application.Abstractions.Email;
using MyTemplaceX.Application.Abstractions.Email.Templates;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths.Helpers;
using MyTemplaceX.Domain.Entities;
using MyTemplaceX.Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace MyTemplaceX.Application.Services.Auths;

public class EmailChangeService(
    IAuthRepository authRepository,
    IEmailSender emailSender,
    IUnitOfWork unitOfWork,
    IOptions<AuthOptions> authOptions,
    AuthLinkBuilder authLinkBuilder) : IEmailChangeService
{
    private readonly AuthOptions _authOptions = authOptions.Value;

    public async Task RequestEmailChangeAsync(Guid userId, string newEmail, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newEmail);

        User? user = await authRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException("User not found.");
        }

        string normalizedNewEmail = newEmail.ToLowerInvariant();

        bool emailExists = await authRepository.UserExistsByEmailAsync(normalizedNewEmail, cancellationToken);
        if (emailExists)
        {
            throw new InvalidOperationException("Email address is already taken.");
        }

        ChangeEmailRequest request = new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Email = normalizedNewEmail,
            Expires = DateTime.UtcNow.AddHours(_authOptions.EmailChangeExpiryHours),
            Valid = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await unitOfWork.ExecuteAsync(async () =>
        {
            await authRepository.DeleteChangeEmailRequestAsync(normalizedNewEmail, cancellationToken);
            await authRepository.CreateChangeEmailRequestAsync(request, cancellationToken);
        }, cancellationToken);

        string changeLink = authLinkBuilder.BuildEmailChangeLink(request.Id);
        string htmlBody = EmailTemplateBuilder.BuildEmailChangeConfirmationEmailHtml(user.Name, normalizedNewEmail, changeLink);
        await emailSender.SendEmailAsync(normalizedNewEmail, "Confirm email change", htmlBody, cancellationToken: cancellationToken);
    }

    public async Task ChangeEmailAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        ChangeEmailRequest? request = await authRepository.GetChangeEmailRequestByIdAsync(requestId, cancellationToken);
        if (request == null)
        {
            throw new NotFoundException("Change email request not found.");
        }

        if (DateTime.UtcNow > request.Expires)
        {
            throw new InvalidOperationException("Change email request has expired.");
        }

        User? user = await authRepository.GetUserByIdAsync(request.UserId, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException("User not found.");
        }

        user.Email = request.Email;
        user.EmailVerified = null;

        await unitOfWork.ExecuteAsync(async () =>
        {
            await authRepository.UpdateUserAsync(user, cancellationToken);
            await authRepository.DeleteChangeEmailRequestAsync(request.Email, cancellationToken);
        }, cancellationToken);
    }
}
