namespace MyTemplaceX.Infrastructure.Caching.Membership;

/// <summary>
/// Service for caching membership and organization access related data.
/// </summary>
public interface IMembershipCacheService
{
    Task<bool?> GetIsMemberAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task SetIsMemberAsync(Guid userId, Guid organizationId, bool isMember, CancellationToken cancellationToken = default);
    Task InvalidateIsMemberAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);

    Task<string?> GetUserRoleAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task SetUserRoleAsync(Guid userId, Guid organizationId, string role, CancellationToken cancellationToken = default);
    Task InvalidateUserRoleAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);

    Task<List<Guid>?> GetUserOrganizationIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SetUserOrganizationIdsAsync(Guid userId, List<Guid> orgIds, CancellationToken cancellationToken = default);
    Task InvalidateUserOrganizationIdsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<bool?> GetIsSuperAdminAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SetIsSuperAdminAsync(Guid userId, bool isSuperAdmin, CancellationToken cancellationToken = default);

    Task<bool?> GetIsAdminAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task SetIsAdminAsync(Guid userId, Guid organizationId, bool isAdmin, CancellationToken cancellationToken = default);

    Task InvalidateUserMembershipCachesAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
}
