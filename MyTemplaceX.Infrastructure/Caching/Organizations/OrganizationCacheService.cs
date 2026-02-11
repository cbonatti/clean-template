using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace MyTemplaceX.Infrastructure.Caching.Organizations;

/// <summary>
/// Redis cache for organization data. Used in conjunction with request cache to reduce database load.
/// </summary>
public class OrganizationCacheService(
    IDistributedCache cache,
    ILogger<OrganizationCacheService> logger) : BaseCacheService(cache, logger), IOrganizationCacheService
{
    private const string UserOrganizationsKeyPrefix = "organization:userOrgs:";

    public Task<List<Organization>?> GetUserOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return GetFromCacheAsync<List<Organization>>(UserOrganizationsKeyPrefix + userId, "userOrganizations", cancellationToken);
    }

    public Task SetUserOrganizationsAsync(Guid userId, List<Organization> organizations, CancellationToken cancellationToken = default)
    {
        return SetInCacheAsync(UserOrganizationsKeyPrefix + userId, organizations, "userOrganizations", cancellationToken);
    }

    public Task InvalidateUserOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return InvalidateCacheAsync(UserOrganizationsKeyPrefix + userId, "userOrganizations", cancellationToken);
    }
}
