using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Users.Queries.GetNotificationRecipients;
using MyTemplaceX.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Infrastructure.Persistence.Repositories;

[ExcludeFromCodeCoverage]
public class UserRepository(ApplicationDbContext context) : IUserRepository
{
    public async Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<string?> GetUserNameByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.Name)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<string?> GetUserImageUrlByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.Image)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Dictionary<Guid, string?>> GetUserImageUrlsByIdsAsync(IReadOnlyList<Guid> userIds, CancellationToken cancellationToken = default)
    {
        if (userIds is null || userIds.Count == 0)
        {
            return new Dictionary<Guid, string?>();
        }

        return await context.Users
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Image })
            .ToDictionaryAsync(u => u.Id, u => u.Image, cancellationToken);
    }

    public async Task<User> UpdateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        user.UpdatedAt = DateTime.UtcNow;
        context.Users.Update(user);
        return user;
    }

    public async Task UpdateUserPasswordAsync(Guid userId, string hashedPassword, CancellationToken cancellationToken = default)
    {
        User? user = await context.Users.FindAsync([userId], cancellationToken);
        if (user != null)
        {
            user.Password = hashedPassword;
            user.UpdatedAt = DateTime.UtcNow;
        }
    }

    public async Task<bool> IsEmailAvailableAsync(string email, Guid? excludeUserId = null, CancellationToken cancellationToken = default)
    {
        string normalizedEmail = email.ToLowerInvariant();
        IQueryable<User> query = context.Users.Where(u => u.Email != null && u.Email.ToLower() == normalizedEmail);

        if (excludeUserId.HasValue)
        {
            query = query.Where(u => u.Id != excludeUserId.Value);
        }

        return !await query.AnyAsync(cancellationToken);
    }

    public async Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        User? user = await context.Users.FindAsync([userId], cancellationToken);
        if (user != null)
        {
            context.Users.Remove(user);
        }
    }

    /// <inheritdoc />
    public async Task<NotificationRecipient?> GetUserAsTaskAssignedRecipientAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .Where(u => u.Id == userId && u.Email != null && u.EnabledTaskAssignedToMe)
            .Select(u => new NotificationRecipient(u.Email!, u.Name))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
