using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Application.Abstractions.Persistence;

public interface IAuthRepository
{
    // User operations
    Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> UserExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User> CreateUserAsync(User user, CancellationToken cancellationToken = default);
    Task UpdateUserAsync(User user, CancellationToken cancellationToken = default);

    // Session operations
    Task<Session?> GetSessionByTokenAsync(string sessionToken, CancellationToken cancellationToken = default);
    Task<List<Session>> GetUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Session> CreateSessionAsync(Session session, CancellationToken cancellationToken = default);
    Task DeleteSessionAsync(string sessionToken, CancellationToken cancellationToken = default);
    Task DeleteUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task DeleteExpiredSessionsAsync(CancellationToken cancellationToken = default);

    // VerificationToken operations
    Task<VerificationToken?> GetVerificationTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<VerificationToken> CreateVerificationTokenAsync(VerificationToken token, CancellationToken cancellationToken = default);
    Task DeleteVerificationTokenAsync(string identifier, CancellationToken cancellationToken = default);
    Task ExpireVerificationTokenAsync(string identifier, CancellationToken cancellationToken = default);

    // ResetPasswordRequest operations
    Task<ResetPasswordRequest?> GetResetPasswordRequestByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ResetPasswordRequest> CreateResetPasswordRequestAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task DeleteResetPasswordRequestAsync(string email, CancellationToken cancellationToken = default);
    Task ExpireResetPasswordRequestAsync(Guid id, CancellationToken cancellationToken = default);

    // ChangeEmailRequest operations
    Task<ChangeEmailRequest?> GetChangeEmailRequestByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ChangeEmailRequest> CreateChangeEmailRequestAsync(ChangeEmailRequest request, CancellationToken cancellationToken = default);
    Task DeleteChangeEmailRequestAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> IsUserOwnerOfAnyOrganizationAsync(Guid userId, CancellationToken cancellationToken = default);
}
