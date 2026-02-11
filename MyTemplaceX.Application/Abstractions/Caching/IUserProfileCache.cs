using MyTemplaceX.Application.Users.Queries.GetPersonalDetails;

namespace MyTemplaceX.Application.Abstractions.Caching;

/// <summary>
/// Distributed cache for current user profile (GET /api/users/me).
/// Reduces database load when many users load the app and navigate between pages.
/// </summary>
public interface IUserProfileCache
{
    /// <summary>Gets cached personal details for the user, or null if not cached.</summary>
    Task<PersonalDetail?> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Stores personal details in cache.</summary>
    Task SetAsync(Guid userId, PersonalDetail detail, CancellationToken cancellationToken = default);

    /// <summary>Invalidates cache for the user (call after profile or avatar update).</summary>
    Task InvalidateAsync(Guid userId, CancellationToken cancellationToken = default);
}
