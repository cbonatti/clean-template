using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Infrastructure.Persistence.Repositories;

[ExcludeFromCodeCoverage]
public class OrganizationRepository(ApplicationDbContext context) : IOrganizationRepository
{
    public async Task<List<Organization>> GetOrganizationsAsync(CancellationToken cancellationToken = default)
    {
        List<Organization> organizations = await context.Organizations
            .OrderBy(o => o.Name)
            .ToListAsync(cancellationToken);

        List<Guid> organizationIds = organizations.Select(o => o.Id).ToList();
        Dictionary<Guid, int> memberCounts = await context.Memberships
            .Where(m => organizationIds.Contains(m.OrganizationId))
            .GroupBy(m => m.OrganizationId)
            .Select(g => new { OrganizationId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.OrganizationId, x => x.Count, cancellationToken);

        return organizations.ToList();
    }

    public async Task<List<Organization>> GetUserOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        List<Membership> memberships = await context.Memberships
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        List<Guid> organizationIds = memberships.Select(m => m.OrganizationId).ToList();

        List<Organization> organizations = await context.Organizations
            .Where(o => organizationIds.Contains(o.Id))
            .ToListAsync(cancellationToken);

        // Get member counts for each organization
        Dictionary<Guid, int> memberCounts = await context.Memberships
            .Where(m => organizationIds.Contains(m.OrganizationId))
            .GroupBy(m => m.OrganizationId)
            .Select(g => new { OrganizationId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.OrganizationId, x => x.Count, cancellationToken);

        // Sort by membership creation order and map to DTOs
        List<Organization> result = memberships
            .Join(
                organizations,
                m => m.OrganizationId,
                o => o.Id,
                (m, o) => o)
            .ToList();

        return result;
    }

    public async Task<Organization?> GetOrganizationByIdAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        Organization? org = await context.Organizations
            .Where(o => o.Id == organizationId)
            .FirstOrDefaultAsync(cancellationToken);

        return org;
    }

    public async Task<Organization?> GetOrganizationDetailsAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        Organization? org = await context.Organizations
            .Where(o => o.Id == organizationId)
            .FirstOrDefaultAsync(cancellationToken);

        return org;
    }

    public async Task<bool> OrganizationExistsAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await context.Organizations
            .AnyAsync(o => o.Id == organizationId, cancellationToken);
    }

    public async Task<bool> SlugIsAvailableAsync(string slug, Guid? excludeOrganizationId = null, CancellationToken cancellationToken = default)
    {
        IQueryable<Organization> query = context.Organizations.Where(o => o.Slug == slug);

        if (excludeOrganizationId.HasValue)
        {
            query = query.Where(o => o.Id != excludeOrganizationId.Value);
        }

        return !await query.AnyAsync(cancellationToken);
    }

    public async Task<string?> GetSlugAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await context.Organizations
            .Where(o => o.Id == organizationId)
            .Select(o => o.Slug)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Organization> UpdateOrganizationAsync(Guid organizationId, Organization organization, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(organization);
        Organization? org = await context.Organizations.FindAsync([organizationId], cancellationToken);
        if (org == null)
        {
            throw new InvalidOperationException("Organization not found");
        }

        org.Name = organization.Name;
        org.Address = organization.Address;
        org.Phone = organization.Phone;
        org.Email = organization.Email;
        org.Website = organization.Website;

        return org;
    }

    public async Task UpdateOrganizationSlugAsync(Guid organizationId, string slug, CancellationToken cancellationToken = default)
    {
        Organization? org = await context.Organizations.FindAsync([organizationId], cancellationToken);
        if (org == null)
        {
            throw new InvalidOperationException("Organization not found");
        }

        org.Slug = slug;
    }

    public async Task UpdateOrganizationLogoAsync(Guid organizationId, string? logo, CancellationToken cancellationToken = default)
    {
        Organization? org = await context.Organizations.FindAsync([organizationId], cancellationToken);
        if (org == null)
        {
            throw new InvalidOperationException("Organization not found");
        }

        org.Logo = logo;
    }

    public async Task DeleteOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        Organization? org = await context.Organizations.FindAsync([organizationId], cancellationToken);
        if (org != null)
        {
            context.Organizations.Remove(org);
        }
    }

    public async Task<Organization> CreateOrganizationAsync(Organization organization, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(organization);
        Organization org = new()
        {
            Id = organization.Id,
            Name = organization.Name,
            Slug = organization.Slug,
            Logo = organization.Logo
        };

        context.Organizations.Add(org);

        return org;
    }
}