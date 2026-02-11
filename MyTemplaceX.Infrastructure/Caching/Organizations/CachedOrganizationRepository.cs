using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember;
using MyTemplaceX.Domain.Entities;
using MyTemplaceX.Infrastructure.Persistence.Repositories;

namespace MyTemplaceX.Infrastructure.Caching.Organizations;

/// <summary>
/// Decorator for IOrganizationRepository that adds distributed cache (cache-aside) for
/// GetUserOrganizationsAsync and invalidates cache on write operations that affect user organization lists.
/// </summary>
public sealed class CachedOrganizationRepository(
    IOrganizationRepository inner,
    IOrganizationCacheService cache,
    MembershipRepository membershipRepository) : IOrganizationRepository
{
    public Task<List<Organization>> GetOrganizationsAsync(CancellationToken cancellationToken = default)
    {
        return inner.GetOrganizationsAsync(cancellationToken);
    }

    public async Task<List<Organization>> GetUserOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        List<Organization>? cached = await cache.GetUserOrganizationsAsync(userId, cancellationToken);
        if (cached != null)
        {
            return cached;
        }

        List<Organization> organizations = await inner.GetUserOrganizationsAsync(userId, cancellationToken);
        await cache.SetUserOrganizationsAsync(userId, organizations, cancellationToken);
        return organizations;
    }

    public Task<Organization?> GetOrganizationByIdAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return inner.GetOrganizationByIdAsync(organizationId, cancellationToken);
    }

    public Task<Organization?> GetOrganizationDetailsAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return inner.GetOrganizationDetailsAsync(organizationId, cancellationToken);
    }

    public Task<bool> OrganizationExistsAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return inner.OrganizationExistsAsync(organizationId, cancellationToken);
    }

    public Task<bool> SlugIsAvailableAsync(string slug, Guid? excludeOrganizationId = null, CancellationToken cancellationToken = default)
    {
        return inner.SlugIsAvailableAsync(slug, excludeOrganizationId, cancellationToken);
    }

    public Task<string?> GetSlugAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return inner.GetSlugAsync(organizationId, cancellationToken);
    }

    public Task<Organization> CreateOrganizationAsync(Organization organization, CancellationToken cancellationToken = default)
    {
        return inner.CreateOrganizationAsync(organization, cancellationToken);
    }

    public async Task<Organization> UpdateOrganizationAsync(Guid organizationId, Organization organization, CancellationToken cancellationToken = default)
    {
        Organization result = await inner.UpdateOrganizationAsync(organizationId, organization, cancellationToken);
        await InvalidateUserOrganizationsCacheForMembersAsync(organizationId, cancellationToken);
        return result;
    }

    public Task UpdateOrganizationSlugAsync(Guid organizationId, string slug, CancellationToken cancellationToken = default)
    {
        return inner.UpdateOrganizationSlugAsync(organizationId, slug, cancellationToken);
    }

    public async Task UpdateOrganizationLogoAsync(Guid organizationId, string? logo, CancellationToken cancellationToken = default)
    {
        await inner.UpdateOrganizationLogoAsync(organizationId, logo, cancellationToken);
        await InvalidateUserOrganizationsCacheForMembersAsync(organizationId, cancellationToken);
    }

    public async Task DeleteOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        await inner.DeleteOrganizationAsync(organizationId, cancellationToken);
        await InvalidateUserOrganizationsCacheForMembersAsync(organizationId, cancellationToken);
    }

    private async Task InvalidateUserOrganizationsCacheForMembersAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        List<MemberUser> members = await membershipRepository.GetOrganizationMembersAsync(organizationId, cancellationToken);
        foreach (MemberUser member in members)
        {
            await cache.InvalidateUserOrganizationsAsync(member.Id, cancellationToken);
        }
    }
}
