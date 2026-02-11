using MyTemplaceX.Application.Abstractions.Persistence;

namespace MyTemplaceX.Application.Services.Users.Helpers;

/// <summary>
/// Helper for account deletion cascade. Performs the transactional cleanup of user-related data.
/// </summary>
public class AccountDeletionHelper(
    IAuthRepository authRepository,
    IUserRepository userRepository,
    IInvitationRepository invitationRepository,
    IMembershipRepository membershipRepository,
    IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Deletes all user-related data in a single transaction: sessions, verification tokens,
    /// reset/change email requests, invitations, memberships, and finally the user.
    /// </summary>
    public async Task DeleteAccountAsync(Guid userId, string? userEmail, CancellationToken cancellationToken = default)
    {
        await unitOfWork.ExecuteAsync(async () =>
        {
            await authRepository.DeleteUserSessionsAsync(userId, cancellationToken);

            if (!string.IsNullOrWhiteSpace(userEmail))
            {
                await authRepository.DeleteVerificationTokenAsync(userEmail, cancellationToken);
                await authRepository.DeleteResetPasswordRequestAsync(userEmail, cancellationToken);
                await authRepository.DeleteChangeEmailRequestAsync(userEmail, cancellationToken);
                await invitationRepository.DeleteInvitationsByEmailAsync(userEmail, cancellationToken);
            }

            await membershipRepository.DeleteUserMembershipsAsync(userId, cancellationToken);
            await userRepository.DeleteUserAsync(userId, cancellationToken);
        }, cancellationToken);
    }
}
