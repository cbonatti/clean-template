using MyTemplaceX.Application.Auth.Commands.Login;
using MyTemplaceX.Application.Auth.Commands.Register;
using MyTemplaceX.Application.Auth.Queries.GetSession;
using MyTemplaceX.Application.Auth.Queries.Login;
using MyTemplaceX.Application.Auth.Queries.Register;
using MyTemplaceX.Application.Abstractions.Encryptions;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths.Helpers;
using MyTemplaceX.Application.Services.Organizations;
using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MyTemplaceX.Application.Services.Auths;

public class AuthenticationService(
    IAuthRepository authRepository,
    IMembershipRepository membershipRepository,
    IOrganizationService organizationService,
    IPasswordHasher passwordHasher,
    IOptions<AuthOptions> authOptions,
    IEmailVerificationService emailVerificationService,
    IPasswordResetService passwordResetService,
    IEmailChangeService emailChangeService,
    ILogger<AuthenticationService> logger) : IAuthenticationService
{
    private readonly AuthOptions _authOptions = authOptions.Value;

    public async Task<RegisterResult> RegisterAsync(RegisterCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Email);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Password);

        string normalizedEmail = command.Email.ToLowerInvariant();

        bool userExists = await authRepository.UserExistsByEmailAsync(normalizedEmail, cancellationToken);
        if (userExists)
        {
            throw new InvalidOperationException("Email address is already taken.");
        }

        PasswordValidator.Validate(command.Password, _authOptions.MinimumPasswordLength);

        string hashedPassword = passwordHasher.Hash(command.Password, _authOptions.BcryptSaltLength);

        User user = new()
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            Name = command.Name,
            Password = hashedPassword,
            Locale = "pt-BR",
            CompletedOnboarding = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        User createdUser = await authRepository.CreateUserAsync(user, cancellationToken);

        try
        {
            await emailVerificationService.SendVerificationEmailAsync(normalizedEmail, command.Name, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send verification email to {Email}", normalizedEmail);
        }

        return new RegisterResult(createdUser.Id, createdUser.Email ?? string.Empty);
    }

    public async Task<LoginResult> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Email);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Password);

        string normalizedEmail = command.Email.ToLowerInvariant();

        User? user = await authRepository.GetUserByEmailAsync(normalizedEmail, cancellationToken);
        if (user == null || string.IsNullOrEmpty(user.Password))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        bool passwordValid = passwordHasher.Verify(command.Password, user.Password);
        if (!passwordValid)
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        user.LastLogin = DateTime.UtcNow;
        await authRepository.UpdateUserAsync(user, cancellationToken);

        string sessionToken = Guid.NewGuid().ToString();
        DateTime expires = DateTime.UtcNow.AddSeconds(_authOptions.SessionMaxAgeSeconds);

        Session session = new()
        {
            SessionToken = sessionToken,
            UserId = user.Id,
            Expires = expires,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await authRepository.CreateSessionAsync(session, cancellationToken);

        List<Organization> userOrgs = await organizationService.GetUserOrganizationsAsync(user.Id, cancellationToken);
        Guid? defaultOrganizationId = userOrgs.Count > 0 ? userOrgs[0].Id : null;
        string? defaultOrganizationSlug = userOrgs.Count > 0 ? userOrgs[0].Slug : null;

        bool isSuperAdmin = false;
        string? role = null;
        bool isOwner = false;
        if (defaultOrganizationId is { } orgId)
        {
            Membership? membership = await membershipRepository.GetMembershipAsync(user.Id, orgId, cancellationToken);
            if (membership != null)
            {
                role = membership.Role;
                isSuperAdmin = role.Equals("superAdmin", StringComparison.OrdinalIgnoreCase);
                isOwner = membership.IsOwner;
            }
        }

        AuthUser authUser = new(user.Id, user.Email ?? string.Empty, user.Name, user.Image);
        return new LoginResult(
            sessionToken,
            expires,
            authUser,
            defaultOrganizationId,
            defaultOrganizationSlug,
            role,
            isSuperAdmin,
            isOwner);
    }

    public async Task LogoutAsync(string sessionToken, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionToken);
        await authRepository.DeleteSessionAsync(sessionToken, cancellationToken);
    }

    public Task VerifyEmailWithTokenAsync(string token, CancellationToken cancellationToken = default)
        => emailVerificationService.VerifyEmailWithTokenAsync(token, cancellationToken);

    public Task VerifyEmailWithOtpAsync(string otp, CancellationToken cancellationToken = default)
        => emailVerificationService.VerifyEmailWithOtpAsync(otp, cancellationToken);

    public Task ResendVerificationEmailAsync(string email, CancellationToken cancellationToken = default)
        => emailVerificationService.ResendVerificationEmailAsync(email, cancellationToken);

    public Task SendPasswordResetInstructionsAsync(string email, CancellationToken cancellationToken = default)
        => passwordResetService.SendPasswordResetInstructionsAsync(email, cancellationToken);

    public Task ResetPasswordAsync(Guid requestId, string newPassword, CancellationToken cancellationToken = default)
        => passwordResetService.ResetPasswordAsync(requestId, newPassword, cancellationToken);

    public Task RequestEmailChangeAsync(Guid userId, string newEmail, CancellationToken cancellationToken = default)
        => emailChangeService.RequestEmailChangeAsync(userId, newEmail, cancellationToken);

    public Task ChangeEmailAsync(Guid requestId, CancellationToken cancellationToken = default)
        => emailChangeService.ChangeEmailAsync(requestId, cancellationToken);

    public async Task<List<UserSession>> GetUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        List<Session> sessions = await authRepository.GetUserSessionsAsync(userId, cancellationToken);
        return sessions.ConvertAll(s => new UserSession(s.SessionToken, s.Expires, s.CreatedAt));
    }

    public Task DeleteSessionAsync(string sessionToken, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionToken);
        return authRepository.DeleteSessionAsync(sessionToken, cancellationToken);
    }
}
