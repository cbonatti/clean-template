using MyTemplaceX.Application.Abstractions.Blob;
using MyTemplaceX.Application.Abstractions.Caching;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Organizations.Commands.CreateOrganization;
using MyTemplaceX.Application.Organizations.Commands.UpdateOrganization;
using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Application.Services.Organizations;

public static class OrganizationLogoLimits
{
    public const int MaxUrlLength = 2048;

    /// <summary>Validates that the logo value is a blob reference (container:blobName) or null.</summary>
    public static void ValidateLogoReferenceOrNull(string? logo)
    {
        if (string.IsNullOrEmpty(logo))
            return;
        if (logo.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Base64 or data URL is not accepted. Use the logo upload endpoint and pass the returned reference.");
        if (logo.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || logo.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Store only blob reference (from logo upload), not full URL.");
        if (!BlobReference.TryParse(logo, out _, out _))
            throw new ArgumentException("Logo must be a blob reference (container:blobName) from the logo upload endpoint or null.");
        if (logo.Length > MaxUrlLength)
            throw new ArgumentException($"Logo reference must not exceed {MaxUrlLength} characters.");
    }
}

public class OrganizationService(
    IOrganizationRepository organizationRepository,
    IMembershipRepository membershipRepository,
    IUnitOfWork unitOfWork,
    IRequestCache requestCache,
    IBlobStorageService blobStorageService) : IOrganizationService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    public async Task<List<Organization>> GetOrganizationsAsync(CancellationToken cancellationToken = default)
    {
        return await organizationRepository.GetOrganizationsAsync(cancellationToken);
    }

    public async Task<List<Organization>> GetUserOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await requestCache.GetOrSetAsync(
            RequestCacheKeys.UserOrganizations(userId),
            () => organizationRepository.GetUserOrganizationsAsync(userId, cancellationToken));
    }

    public async Task<Organization?> GetOrganizationByIdAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await organizationRepository.GetOrganizationByIdAsync(organizationId, cancellationToken);
    }

    public async Task<Organization?> GetOrganizationDetailsAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await organizationRepository.GetOrganizationDetailsAsync(organizationId, cancellationToken);
    }

    public async Task<bool> SlugIsAvailableAsync(string slug, Guid? excludeOrganizationId = null, CancellationToken cancellationToken = default)
    {
        return await organizationRepository.SlugIsAvailableAsync(slug, excludeOrganizationId, cancellationToken);
    }

    public async Task<Organization> CreateOrganizationAsync(CreateOrganizationCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        OrganizationLogoLimits.ValidateLogoReferenceOrNull(command.Logo);
        Guid id = command.Id == Guid.Empty ? Guid.NewGuid() : command.Id;
        Organization organization = new()
        {
            Id = id,
            Name = command.Name,
            Slug = command.Slug,
            Logo = command.Logo
        };
        Organization created = await organizationRepository.CreateOrganizationAsync(organization, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return created;
    }

    public async Task<Organization> UpdateOrganizationAsync(Guid organizationId, UpdateOrganizationCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        Organization organization = new()
        {
            Name = command.Name,
            Address = command.Address,
            Phone = command.Phone,
            Email = command.Email,
            Website = command.Website
        };
        Organization updated = await organizationRepository.UpdateOrganizationAsync(organizationId, organization, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        return updated;
    }

    public async Task UpdateOrganizationSlugAsync(Guid organizationId, string slug, CancellationToken cancellationToken = default)
    {
        await organizationRepository.UpdateOrganizationSlugAsync(organizationId, slug, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task DeleteOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        await organizationRepository.DeleteOrganizationAsync(organizationId, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task<string?> GetOrganizationLogoAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        Organization? organization = await organizationRepository.GetOrganizationByIdAsync(organizationId, cancellationToken);
        return organization?.Logo;
    }

    public async Task UpdateOrganizationLogoAsync(Guid organizationId, string? logo, CancellationToken cancellationToken = default)
    {
        OrganizationLogoLimits.ValidateLogoReferenceOrNull(logo);

        Organization? org = await organizationRepository.GetOrganizationByIdAsync(organizationId, cancellationToken);
        if (org == null)
        {
            throw new InvalidOperationException("Organization not found");
        }

        string? oldLogoUrl = org.Logo;
        if (oldLogoUrl != null && logo == null)
        {
            try
            {
                _ = await blobStorageService.DeleteFileAsync(oldLogoUrl, cancellationToken);
            }
            catch
            {
                // Best-effort delete; ignore if blob is external or already gone
            }
        }

        await organizationRepository.UpdateOrganizationLogoAsync(organizationId, logo, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
    }

    public Task<bool> IsUserMemberOfOrganizationAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return membershipRepository.IsUserMemberOfOrganizationAsync(userId, organizationId, cancellationToken);
    }
}