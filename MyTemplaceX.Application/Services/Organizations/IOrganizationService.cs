using MyTemplaceX.Application.Organizations.Commands.CreateOrganization;
using MyTemplaceX.Application.Organizations.Commands.UpdateOrganization;
using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Application.Services.Organizations;

public interface IOrganizationService
{
    Task<List<Organization>> GetOrganizationsAsync(CancellationToken cancellationToken = default);
    Task<List<Organization>> GetUserOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Organization?> GetOrganizationByIdAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<Organization?> GetOrganizationDetailsAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> SlugIsAvailableAsync(string slug, Guid? excludeOrganizationId = null, CancellationToken cancellationToken = default);
    Task<Organization> CreateOrganizationAsync(CreateOrganizationCommand command, CancellationToken cancellationToken = default);
    Task<Organization> UpdateOrganizationAsync(Guid organizationId, UpdateOrganizationCommand command, CancellationToken cancellationToken = default);
    Task UpdateOrganizationSlugAsync(Guid organizationId, string slug, CancellationToken cancellationToken = default);
    Task DeleteOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<string?> GetOrganizationLogoAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task UpdateOrganizationLogoAsync(Guid organizationId, string? logo, CancellationToken cancellationToken = default);
    Task<bool> IsUserMemberOfOrganizationAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
}