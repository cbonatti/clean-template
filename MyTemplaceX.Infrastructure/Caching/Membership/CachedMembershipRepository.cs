using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember;

namespace MyTemplaceX.Infrastructure.Caching.Membership;

/// <summary>
/// Decorator for IMembershipRepository that adds distributed cache (cache-aside) for
/// IsUserMemberOfOrganizationAsync, GetUserMembershipOrganizationIdsAsync, IsSuperAdminAsync,
/// IsAdminAsync, GetUserRoleAsync, and invalidates cache on write operations.
/// </summary>
public sealed class CachedMembershipRepository(IMembershipRepository inner, IMembershipCacheService cache) : IMembershipRepository
{
    public async Task<bool> IsUserMemberOfOrganizationAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        bool? cached = await cache.GetIsMemberAsync(userId, organizationId, cancellationToken);
        if (cached.HasValue)
        {
            return cached.Value;
        }

        bool isMember = await inner.IsUserMemberOfOrganizationAsync(userId, organizationId, cancellationToken);
        await cache.SetIsMemberAsync(userId, organizationId, isMember, cancellationToken);
        return isMember;
    }

    public Task<List<Guid>> AreUsersMembersOfOrganizationAsync(List<Guid> userIds, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return inner.AreUsersMembersOfOrganizationAsync(userIds, organizationId, cancellationToken);
    }

    public async Task<bool> IsSuperAdminAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        bool? cached = await cache.GetIsSuperAdminAsync(userId, cancellationToken);
        if (cached.HasValue)
        {
            return cached.Value;
        }

        bool isSuperAdmin = await inner.IsSuperAdminAsync(userId, cancellationToken);
        await cache.SetIsSuperAdminAsync(userId, isSuperAdmin, cancellationToken);
        return isSuperAdmin;
    }

    public async Task<bool> IsAdminAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        bool? cached = await cache.GetIsAdminAsync(userId, organizationId, cancellationToken);
        if (cached.HasValue)
        {
            return cached.Value;
        }

        bool isAdmin = await inner.IsAdminAsync(userId, organizationId, cancellationToken);
        await cache.SetIsAdminAsync(userId, organizationId, isAdmin, cancellationToken);
        return isAdmin;
    }

    public async Task<List<Guid>> GetUserMembershipOrganizationIdsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        List<Guid>? cached = await cache.GetUserOrganizationIdsAsync(userId, cancellationToken);
        if (cached != null)
        {
            return cached;
        }

        List<Guid> orgIds = await inner.GetUserMembershipOrganizationIdsAsync(userId, cancellationToken);
        await cache.SetUserOrganizationIdsAsync(userId, orgIds, cancellationToken);
        return orgIds;
    }

    public async Task<string?> GetUserRoleAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        string? cached = await cache.GetUserRoleAsync(userId, organizationId, cancellationToken);
        if (cached != null)
        {
            return cached;
        }

        string? role = await inner.GetUserRoleAsync(userId, organizationId, cancellationToken);
        if (role != null)
        {
            await cache.SetUserRoleAsync(userId, organizationId, role, cancellationToken);
        }

        return role;
    }

    public Task<List<MemberUser>> GetOrganizationMembersAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return inner.GetOrganizationMembersAsync(organizationId, cancellationToken);
    }

    public Task<Domain.Entities.Membership?> GetMembershipAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return inner.GetMembershipAsync(userId, organizationId, cancellationToken);
    }

    public async Task<Domain.Entities.Membership> CreateMembershipAsync(Domain.Entities.Membership membership, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(membership);
        Domain.Entities.Membership result = await inner.CreateMembershipAsync(membership, cancellationToken);
        await cache.InvalidateUserMembershipCachesAsync(membership.UserId, membership.OrganizationId, cancellationToken);
        await cache.InvalidateUserOrganizationIdsAsync(membership.UserId, cancellationToken);
        return result;
    }

    public async Task UpdateMembershipRoleAsync(Guid userId, Guid organizationId, string role, CancellationToken cancellationToken = default)
    {
        await inner.UpdateMembershipRoleAsync(userId, organizationId, role, cancellationToken);
        await cache.InvalidateUserMembershipCachesAsync(userId, organizationId, cancellationToken);
        await cache.InvalidateUserOrganizationIdsAsync(userId, cancellationToken);
    }

    public async Task DeleteMembershipAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        await inner.DeleteMembershipAsync(userId, organizationId, cancellationToken);
        await cache.InvalidateUserMembershipCachesAsync(userId, organizationId, cancellationToken);
        await cache.InvalidateUserOrganizationIdsAsync(userId, cancellationToken);
    }

    public async Task DeleteUserMembershipsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await inner.DeleteUserMembershipsAsync(userId, cancellationToken);
        await cache.InvalidateUserOrganizationIdsAsync(userId, cancellationToken);
    }

    public Task<bool> IsOwnerAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return inner.IsOwnerAsync(userId, organizationId, cancellationToken);
    }

    public async Task UpdateOwnershipAsync(Guid currentOwnerId, Guid newOwnerId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        await inner.UpdateOwnershipAsync(currentOwnerId, newOwnerId, organizationId, cancellationToken);
        await cache.InvalidateUserMembershipCachesAsync(currentOwnerId, organizationId, cancellationToken);
        await cache.InvalidateUserMembershipCachesAsync(newOwnerId, organizationId, cancellationToken);
        await cache.InvalidateUserOrganizationIdsAsync(currentOwnerId, cancellationToken);
        await cache.InvalidateUserOrganizationIdsAsync(newOwnerId, cancellationToken);
    }
}
