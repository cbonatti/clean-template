using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Infrastructure.Caching.Organizations;

/// <summary>
/// Service for caching organization data in Redis (used in conjunction with request cache).
/// </summary>
public interface IOrganizationCacheService
{
    Task<List<Organization>?> GetUserOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SetUserOrganizationsAsync(Guid userId, List<Organization> organizations, CancellationToken cancellationToken = default);
    Task InvalidateUserOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default);
}
