using MyTemplaceX.Application.Abstractions.Caching;
using MyTemplaceX.Application.Users.Queries.GetPersonalDetails;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace MyTemplaceX.Infrastructure.Caching.UserProfile;

/// <summary>
/// Caches current user profile (PersonalDetail) to reduce DB load for GET /api/users/me.
/// TTL 30 days; invalidated on profile or avatar update.
/// </summary>
public sealed class UserProfileCacheService(
    IDistributedCache cache,
    ILogger<UserProfileCacheService> logger) : BaseCacheService(cache, logger), IUserProfileCache
{
    private static readonly TimeSpan ProfileCacheTtl = TimeSpan.FromDays(30);
    private static readonly DistributedCacheEntryOptions ProfileCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = ProfileCacheTtl
    };

    public async Task<PersonalDetail?> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        string key = CacheKeys.UserProfile(userId);
        return await GetFromCacheAsync<PersonalDetail>(key, "userProfile", cancellationToken);
    }

    public async Task SetAsync(Guid userId, PersonalDetail detail, CancellationToken cancellationToken = default)
    {
        string key = CacheKeys.UserProfile(userId);
        try
        {
            string json = JsonSerializer.Serialize(detail);
            using CancellationTokenSource linkedCts = CreateLinkedTimeoutToken(cancellationToken);
            await Cache.SetStringAsync(key, json, ProfileCacheOptions, linkedCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            if (!IsTimeoutException(ex))
                LogCacheSetFailed(ex, "userProfile");
        }
    }

    public async Task InvalidateAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        string key = CacheKeys.UserProfile(userId);
        await InvalidateCacheAsync(key, "userProfile", cancellationToken);
    }
}
