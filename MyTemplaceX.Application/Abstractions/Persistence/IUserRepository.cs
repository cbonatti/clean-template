using MyTemplaceX.Application.Users.Queries.GetNotificationRecipients;
using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<string?> GetUserNameByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<string?> GetUserImageUrlByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets image URLs for multiple users in a single query. Returns userId -> imageUrl mapping.
    /// </summary>
    Task<Dictionary<Guid, string?>> GetUserImageUrlsByIdsAsync(IReadOnlyList<Guid> userIds, CancellationToken cancellationToken = default);
    Task<User> UpdateUserAsync(User user, CancellationToken cancellationToken = default);
    Task UpdateUserPasswordAsync(Guid userId, string hashedPassword, CancellationToken cancellationToken = default);
    Task<bool> IsEmailAvailableAsync(string email, Guid? excludeUserId = null, CancellationToken cancellationToken = default);
    Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a user as notification recipient if they have task notifications enabled for direct assignment.
    /// </summary>
    Task<NotificationRecipient?> GetUserAsTaskAssignedRecipientAsync(Guid userId, CancellationToken cancellationToken = default);
}
