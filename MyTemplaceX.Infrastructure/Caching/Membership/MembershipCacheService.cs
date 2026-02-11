using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace MyTemplaceX.Infrastructure.Caching.Membership;

/// <summary>
/// Service for caching membership and organization access related data.
/// </summary>
public class MembershipCacheService(
    IDistributedCache cache,
    ILogger<MembershipCacheService> logger) : BaseCacheService(cache, logger), IMembershipCacheService
{
    public async Task<bool?> GetIsMemberAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        string? cached = await GetStringFromCacheAsync(CacheKeys.IsMember(userId, organizationId), "isMember", cancellationToken);
        return cached != null && bool.TryParse(cached, out bool result) ? result : null;
    }

    public Task SetIsMemberAsync(Guid userId, Guid organizationId, bool isMember, CancellationToken cancellationToken = default)
    {
        return SetStringInCacheAsync(CacheKeys.IsMember(userId, organizationId), isMember.ToString(), "isMember", cancellationToken);
    }

    public Task InvalidateIsMemberAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return InvalidateCacheAsync(CacheKeys.IsMember(userId, organizationId), "isMember", cancellationToken);
    }

    public Task<string?> GetUserRoleAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return GetStringFromCacheAsync(CacheKeys.UserRole(userId, organizationId), "userRole", cancellationToken);
    }

    public Task SetUserRoleAsync(Guid userId, Guid organizationId, string role, CancellationToken cancellationToken = default)
    {
        return SetStringInCacheAsync(CacheKeys.UserRole(userId, organizationId), role, "userRole", cancellationToken);
    }

    public Task InvalidateUserRoleAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return InvalidateCacheAsync(CacheKeys.UserRole(userId, organizationId), "userRole", cancellationToken);
    }

    public Task<List<Guid>?> GetUserOrganizationIdsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return GetFromCacheAsync<List<Guid>>(CacheKeys.UserOrganizations(userId), "userOrganizationIds", cancellationToken);
    }

    public Task SetUserOrganizationIdsAsync(Guid userId, List<Guid> orgIds, CancellationToken cancellationToken = default)
    {
        return SetInCacheAsync(CacheKeys.UserOrganizations(userId), orgIds, "userOrganizationIds", cancellationToken);
    }

    public Task InvalidateUserOrganizationIdsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return InvalidateCacheAsync(CacheKeys.UserOrganizations(userId), "userOrganizationIds", cancellationToken);
    }

    public async Task<bool?> GetIsSuperAdminAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        string? cached = await GetStringFromCacheAsync(CacheKeys.IsMemberSuperAdmin(userId), "isSuperAdmin", cancellationToken);
        return cached != null && bool.TryParse(cached, out bool result) ? result : null;
    }

    public Task SetIsSuperAdminAsync(Guid userId, bool isSuperAdmin, CancellationToken cancellationToken = default)
    {
        return SetStringInCacheAsync(CacheKeys.IsMemberSuperAdmin(userId), isSuperAdmin.ToString(), "isSuperAdmin", cancellationToken);
    }

    public async Task<bool?> GetIsAdminAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        string? cached = await GetStringFromCacheAsync(CacheKeys.IsAdmin(userId, organizationId), "isAdmin", cancellationToken);
        return cached != null && bool.TryParse(cached, out bool result) ? result : null;
    }

    public Task SetIsAdminAsync(Guid userId, Guid organizationId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        return SetStringInCacheAsync(CacheKeys.IsAdmin(userId, organizationId), isAdmin.ToString(), "isAdmin", cancellationToken);
    }

    public async Task InvalidateUserMembershipCachesAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        await Task.WhenAll(
            InvalidateIsMemberAsync(userId, organizationId, cancellationToken),
            InvalidateUserRoleAsync(userId, organizationId, cancellationToken),
            InvalidateUserOrganizationIdsAsync(userId, cancellationToken),
            InvalidateCacheAsync(CacheKeys.IsMemberSuperAdmin(userId), "isSuperAdmin", cancellationToken),
            InvalidateCacheAsync(CacheKeys.IsAdmin(userId, organizationId), "isAdmin", cancellationToken));
    }
}
