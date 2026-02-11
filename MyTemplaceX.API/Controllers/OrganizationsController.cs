using MyTemplaceX.API.Attributes;
using MyTemplaceX.API.Mapping;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Abstractions.Blob;
using MyTemplaceX.Application.Services.Organizations;
using MyTemplaceX.Contracts.Requests.Organizations;
using MyTemplaceX.Contracts.Responses.Organizations;
using MyTemplaceX.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace MyTemplaceX.API.Controllers;

public static class LogoUploadConstants
{
    public const int MaxFileSizeBytes = 1048576; // 1 MB
    public static readonly string[] AllowedContentTypes = ["image/jpeg", "image/png", "image/gif", "image/webp"];
}

internal static class OrgBlobSasConstants
{
    public static readonly TimeSpan ReadOnlyLogoValidity = TimeSpan.FromMinutes(15);
}

[ApiController]
[Route("api/[controller]")]
public class OrganizationsController(
    IOrganizationService organizationService,
    IUserContext userContext,
    IBlobStorageService blobStorageService,
    IConfiguration configuration,
    ILogger<OrganizationsController> logger) : ControllerBase
{
    [HttpGet]
    [RequireSuperAdmin]
    public async Task<ActionResult<List<OrganizationResponse>>> GetOrganizations(CancellationToken cancellationToken = default)
    {
        try
        {
            List<Organization> organizations = await organizationService.GetOrganizationsAsync(cancellationToken);
            List<OrganizationResponse> list = [];
            foreach (Organization e in organizations)
            {
                OrganizationResponse r = e.ToOrganizationResponse();
                if (BlobReference.IsBlobReference(r.Logo))
                    r.Logo = await blobStorageService.GetReadOnlySasUrlAsync(r.Logo, OrgBlobSasConstants.ReadOnlyLogoValidity, cancellationToken) ?? r.Logo;
                list.Add(r);
            }
            return Ok(list);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting organizations");
            return StatusCode(500, "An error occurred while retrieving organizations");
        }
    }

    [HttpGet("my-organizations")]
    [RequireMember]
    public async Task<ActionResult<List<OrganizationResponse>>> GetMyOrganizations(CancellationToken cancellationToken = default)
    {
        try
        {
            List<Organization> organizations = await organizationService.GetUserOrganizationsAsync(userContext.UserId, cancellationToken);
            List<OrganizationResponse> list = [];
            foreach (Organization e in organizations)
            {
                OrganizationResponse r = e.ToOrganizationResponse();
                if (BlobReference.IsBlobReference(r.Logo))
                    r.Logo = await blobStorageService.GetReadOnlySasUrlAsync(r.Logo, OrgBlobSasConstants.ReadOnlyLogoValidity, cancellationToken) ?? r.Logo;
                list.Add(r);
            }
            return Ok(list);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting user organizations for user {UserId}", userContext.UserId);
            return StatusCode(500, "An error occurred while retrieving organizations");
        }
    }

    [HttpGet("{id}")]
    [RequireMember]
    public async Task<ActionResult<OrganizationResponse>> GetOrganization(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        try
        {
            bool hasAccess = await organizationService.IsUserMemberOfOrganizationAsync(userContext.UserId, id, cancellationToken);
            if (!hasAccess)
            {
                return Forbid("You do not have access to this organization");
            }

            Organization? organization = await organizationService.GetOrganizationByIdAsync(id, cancellationToken);
            if (organization == null)
            {
                return NotFound();
            }

            OrganizationResponse r = organization.ToOrganizationResponse();
            if (BlobReference.IsBlobReference(r.Logo))
                r.Logo = await blobStorageService.GetReadOnlySasUrlAsync(r.Logo, OrgBlobSasConstants.ReadOnlyLogoValidity, cancellationToken) ?? r.Logo;
            return Ok(r);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting organization {OrganizationId}", id);
            return StatusCode(500, "An error occurred while retrieving the organization");
        }
    }

    [HttpGet("{id}/details")]
    [RequireMember]
    public async Task<ActionResult<OrganizationDetailsResponse>> GetOrganizationDetails(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        try
        {
            bool hasAccess = await organizationService.IsUserMemberOfOrganizationAsync(userContext.UserId, id, cancellationToken);
            if (!hasAccess)
            {
                return Forbid("You do not have access to this organization");
            }

            Organization? details = await organizationService.GetOrganizationDetailsAsync(id, cancellationToken);
            if (details == null)
            {
                return NotFound();
            }

            return Ok(details.ToOrganizationDetailsResponse());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting organization details for {OrganizationId}", id);
            return StatusCode(500, "An error occurred while retrieving organization details");
        }
    }

    [HttpPost("{id}/logo/upload")]
    [RequireMember]
    public async Task<ActionResult<object>> UploadOrganizationLogo(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        string? logosContainer = configuration["AzureStorage:CompanyLogosContainer"];
        if (string.IsNullOrEmpty(logosContainer))
        {
            logger.LogError("AzureStorage:CompanyLogosContainer is not configured");
            return StatusCode(500, "Organization logo upload is not configured");
        }

        bool hasAccess = await organizationService.IsUserMemberOfOrganizationAsync(userContext.UserId, id, cancellationToken);
        if (!hasAccess)
        {
            return Forbid("You do not have access to this organization");
        }

        IFormFile? file = Request.Form.Files.GetFile("file") ?? Request.Form.Files.FirstOrDefault();
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "No file provided. Use form field 'file'." });
        }

        if (file.Length > LogoUploadConstants.MaxFileSizeBytes)
        {
            return BadRequest(new { error = $"Logo must not exceed {LogoUploadConstants.MaxFileSizeBytes / 1024} KB." });
        }

        string contentType = file.ContentType ?? "application/octet-stream";
        if (!LogoUploadConstants.AllowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Invalid file type. Allowed: JPEG, PNG, GIF, WebP." });
        }

        try
        {
            Organization? org = await organizationService.GetOrganizationByIdAsync(id, cancellationToken);
            if (org == null)
            {
                return NotFound();
            }

            string? oldLogoUrl = org.Logo;

            await using (Stream stream = file.OpenReadStream())
            {
                string fileName = file.FileName;
                if (string.IsNullOrEmpty(Path.GetExtension(fileName)))
                {
                    fileName = contentType switch
                    {
                        "image/jpeg" => "logo.jpg",
                        "image/png" => "logo.png",
                        "image/gif" => "logo.gif",
                        "image/webp" => "logo.webp",
                        _ => "logo.png"
                    };
                }

                string newUrl = await blobStorageService.UploadFileAsync(stream, fileName, contentType, logosContainer, cancellationToken);

                if (!string.IsNullOrEmpty(oldLogoUrl))
                {
                    try
                    {
                        _ = await blobStorageService.DeleteFileAsync(oldLogoUrl, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Failed to delete previous logo blob {Url}", oldLogoUrl);
                    }
                }

                await organizationService.UpdateOrganizationLogoAsync(id, newUrl, cancellationToken);
                string? displayUrl = await blobStorageService.GetReadOnlySasUrlAsync(newUrl, OrgBlobSasConstants.ReadOnlyLogoValidity, cancellationToken);
                return Ok(new { url = displayUrl ?? newUrl, reference = newUrl });
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error uploading organization logo {OrganizationId}", id);
            return StatusCode(500, "An error occurred while uploading the organization logo");
        }
    }

    [HttpPut("{id}/logo")]
    [RequireMember]
    public async Task<ActionResult<OrganizationResponse>> UpdateOrganizationLogo(
        Guid id,
        [FromBody] UpdateOrganizationLogoRequest request,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        if (request == null)
        {
            return BadRequest("Request body is required");
        }

        try
        {
            bool hasAccess = await organizationService.IsUserMemberOfOrganizationAsync(userContext.UserId, id, cancellationToken);
            if (!hasAccess)
            {
                return Forbid("You do not have access to this organization");
            }

            await organizationService.UpdateOrganizationLogoAsync(id, request.Logo, cancellationToken);

            Organization? updatedOrg = await organizationService.GetOrganizationByIdAsync(id, cancellationToken);
            if (updatedOrg == null)
            {
                return NotFound();
            }

            OrganizationResponse r = updatedOrg.ToOrganizationResponse();
            if (BlobReference.IsBlobReference(r.Logo))
                r.Logo = await blobStorageService.GetReadOnlySasUrlAsync(r.Logo, OrgBlobSasConstants.ReadOnlyLogoValidity, cancellationToken) ?? r.Logo;
            return Ok(r);
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("not found"))
            {
                return NotFound();
            }

            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating organization logo {OrganizationId}", id);
            return StatusCode(500, "An error occurred while updating the organization logo");
        }
    }

    [HttpPut("{id}")]
    [RequireMember]
    public async Task<ActionResult<OrganizationResponse>> UpdateOrganization(Guid id, [FromBody] UpdateOrganizationRequest request, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        if (request == null)
        {
            return BadRequest("Request body is required");
        }

        try
        {
            bool hasAccess = await organizationService.IsUserMemberOfOrganizationAsync(userContext.UserId, id, cancellationToken);
            if (!hasAccess)
            {
                return Forbid("You do not have access to this organization");
            }

            Organization organization = await organizationService.UpdateOrganizationAsync(id, request.ToCommand(), cancellationToken);
            OrganizationResponse r = organization.ToOrganizationResponse();
            if (BlobReference.IsBlobReference(r.Logo))
                r.Logo = await blobStorageService.GetReadOnlySasUrlAsync(r.Logo, OrgBlobSasConstants.ReadOnlyLogoValidity, cancellationToken) ?? r.Logo;
            return Ok(r);
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("not found"))
            {
                return NotFound();
            }

            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating organization {OrganizationId}", id);
            return StatusCode(500, "An error occurred while updating the organization");
        }
    }

    [HttpPut("{id}/slug")]
    [RequireSuperAdmin]
    public async Task<ActionResult<OrganizationResponse>> UpdateOrganizationSlug(Guid id, [FromBody] UpdateOrganizationSlugRequest request, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        if (request == null || string.IsNullOrWhiteSpace(request.Slug))
        {
            return BadRequest("Slug is required");
        }

        try
        {
            bool isAvailable = await organizationService.SlugIsAvailableAsync(request.Slug, id, cancellationToken);
            if (!isAvailable)
            {
                return BadRequest("Slug is already taken");
            }

            await organizationService.UpdateOrganizationSlugAsync(id, request.Slug, cancellationToken);

            Organization? organization = await organizationService.GetOrganizationByIdAsync(id, cancellationToken);
            if (organization == null)
            {
                return NotFound();
            }

            OrganizationResponse r = organization.ToOrganizationResponse();
            if (BlobReference.IsBlobReference(r.Logo))
                r.Logo = await blobStorageService.GetReadOnlySasUrlAsync(r.Logo, OrgBlobSasConstants.ReadOnlyLogoValidity, cancellationToken) ?? r.Logo;
            return Ok(r);
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("not found"))
            {
                return NotFound();
            }

            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating organization slug {OrganizationId}", id);
            return StatusCode(500, "An error occurred while updating the organization slug");
        }
    }

    [HttpGet("check-slug/{slug}")]
    [RequireMember]
    public async Task<ActionResult<CheckSlugResponse>> CheckSlug(string slug, [FromQuery] Guid? excludeOrganizationId = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return BadRequest("slug is required");
        }

        try
        {
            bool isAvailable = await organizationService.SlugIsAvailableAsync(slug, excludeOrganizationId, cancellationToken);
            return Ok(new CheckSlugResponse { IsAvailable = isAvailable });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error checking slug availability for {Slug}", slug);
            return StatusCode(500, "An error occurred while checking slug availability");
        }
    }

    [HttpGet("{id}/logo")]
    [RequireMember]
    public async Task<ActionResult<string?>> GetOrganizationLogo(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        try
        {
            bool hasAccess = await organizationService.IsUserMemberOfOrganizationAsync(userContext.UserId, id, cancellationToken);
            if (!hasAccess)
            {
                return Forbid("You do not have access to this organization");
            }

            string? logo = await organizationService.GetOrganizationLogoAsync(id, cancellationToken);
            if (BlobReference.IsBlobReference(logo))
                logo = await blobStorageService.GetReadOnlySasUrlAsync(logo, OrgBlobSasConstants.ReadOnlyLogoValidity, cancellationToken) ?? logo;
            return Ok(new { logo });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting organization logo for {OrganizationId}", id);
            return StatusCode(500, "An error occurred while retrieving the organization logo");
        }
    }

    [HttpPost]
    [RequireMember]
    public async Task<ActionResult<OrganizationResponse>> CreateOrganization(
        [FromBody] CreateOrganizationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return BadRequest("Request body is required");
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest("Name is required");
        }

        if (string.IsNullOrWhiteSpace(request.Slug))
        {
            return BadRequest("Slug is required");
        }

        try
        {
            bool isAvailable = await organizationService.SlugIsAvailableAsync(request.Slug, null, cancellationToken);
            if (!isAvailable)
            {
                return BadRequest("Slug is already taken");
            }

            Organization organization = await organizationService.CreateOrganizationAsync(request.ToCommand(), cancellationToken);
            OrganizationResponse r = organization.ToOrganizationResponse();
            if (BlobReference.IsBlobReference(r.Logo))
                r.Logo = await blobStorageService.GetReadOnlySasUrlAsync(r.Logo, OrgBlobSasConstants.ReadOnlyLogoValidity, cancellationToken) ?? r.Logo;
            return CreatedAtAction(nameof(GetOrganization), new { id = organization.Id }, r);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating organization");
            return StatusCode(500, "An error occurred while creating the organization");
        }
    }

    [HttpDelete("{id}")]
    [RequireMember]
    public async Task<IActionResult> DeleteOrganization(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        try
        {
            bool hasAccess = await organizationService.IsUserMemberOfOrganizationAsync(userContext.UserId, id, cancellationToken);
            if (!hasAccess)
            {
                return Forbid("You do not have access to this organization");
            }

            await organizationService.DeleteOrganizationAsync(id, cancellationToken);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("not found"))
            {
                return NotFound();
            }

            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting organization {OrganizationId}", id);
            return StatusCode(500, "An error occurred while deleting the organization");
        }
    }
}
