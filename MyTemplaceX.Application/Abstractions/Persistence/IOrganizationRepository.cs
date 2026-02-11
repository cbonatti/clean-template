using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Application.Abstractions.Persistence;

public interface IOrganizationRepository
{
    Task<List<Organization>> GetOrganizationsAsync(CancellationToken cancellationToken = default);
    Task<List<Organization>> GetUserOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Organization?> GetOrganizationByIdAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<Organization?> GetOrganizationDetailsAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> OrganizationExistsAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> SlugIsAvailableAsync(string slug, Guid? excludeOrganizationId = null, CancellationToken cancellationToken = default);
    Task<string?> GetSlugAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<Organization> CreateOrganizationAsync(Organization organization, CancellationToken cancellationToken = default);
    Task<Organization> UpdateOrganizationAsync(Guid organizationId, Organization organization, CancellationToken cancellationToken = default);
    Task UpdateOrganizationSlugAsync(Guid organizationId, string slug, CancellationToken cancellationToken = default);
    Task UpdateOrganizationLogoAsync(Guid organizationId, string? logo, CancellationToken cancellationToken = default);
    Task DeleteOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
}