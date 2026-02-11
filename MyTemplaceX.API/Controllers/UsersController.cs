using MyTemplaceX.API.Attributes;
using MyTemplaceX.API.Mapping;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Abstractions.Blob;
using MyTemplaceX.Application.Auth.Queries.GetSession;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Users;
using MyTemplaceX.Application.Users.Queries.GetPersonalDetails;
using MyTemplaceX.Contracts.Requests.Users;
using MyTemplaceX.Contracts.Responses.Users;
using Microsoft.AspNetCore.Mvc;

namespace MyTemplaceX.API.Controllers;

public static class AvatarUploadConstants
{
    public const int MaxFileSizeBytes = 102400; // 100 KB
    public static readonly string[] AllowedContentTypes = ["image/jpeg", "image/png", "image/gif", "image/webp"];
}

/// <summary>SAS validity for read-only image/logo URLs. Short-lived; generated on demand, not reused.</summary>
public static class BlobSasConstants
{
    public static readonly TimeSpan ReadOnlyImageValidity = TimeSpan.FromMinutes(15);
}

[ApiController]
[Route("api/[controller]")]
public class UsersController(
    IUserService userService,
    IAuthenticationService authService,
    IUserContext userContext,
    IBlobStorageService blobStorageService,
    IConfiguration configuration,
    ILogger<UsersController> logger) : ControllerBase
{
    [HttpGet("me")]
    [RequireMember]
    public async Task<ActionResult<PersonalDetailsResponse>> GetPersonalDetails(CancellationToken cancellationToken = default)
    {
        try
        {
            PersonalDetail details = await userService.GetPersonalDetailsAsync(userContext.UserId, cancellationToken);
            PersonalDetailsResponse response = details.ToPersonalDetailsResponse();
            if (BlobReference.IsBlobReference(response.Image))
                response.Image = await blobStorageService.GetReadOnlySasUrlAsync(response.Image, BlobSasConstants.ReadOnlyImageValidity, cancellationToken) ?? response.Image;
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "User not found");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting personal details");
            return StatusCode(500, "An error occurred while retrieving personal details");
        }
    }

    [HttpPost("me/avatar/upload")]
    [RequireMember]
    public async Task<ActionResult<object>> UploadAvatar(CancellationToken cancellationToken = default)
    {
        string? profileContainer = configuration["AzureStorage:ProfileImagesContainer"];
        if (string.IsNullOrEmpty(profileContainer))
        {
            logger.LogError("AzureStorage:ProfileImagesContainer is not configured");
            return StatusCode(500, "Profile image upload is not configured");
        }

        IFormFile? file = Request.Form.Files.GetFile("file") ?? Request.Form.Files.FirstOrDefault();
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "No file provided. Use form field 'file'." });
        }

        if (file.Length > AvatarUploadConstants.MaxFileSizeBytes)
        {
            return BadRequest(new { error = $"Profile image must not exceed {AvatarUploadConstants.MaxFileSizeBytes / 1024} KB." });
        }

        string contentType = file.ContentType ?? "application/octet-stream";
        if (!AvatarUploadConstants.AllowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Invalid file type. Allowed: JPEG, PNG, GIF, WebP." });
        }

        try
        {
            Guid userId = userContext.UserId;
            PersonalDetail current = await userService.GetPersonalDetailsAsync(userId, cancellationToken);
            string? oldImageUrl = current.Image;

            await using (Stream stream = file.OpenReadStream())
            {
                string fileName = file.FileName;
                if (string.IsNullOrEmpty(Path.GetExtension(fileName)))
                {
                    fileName = contentType switch
                    {
                        "image/jpeg" => "image.jpg",
                        "image/png" => "image.png",
                        "image/gif" => "image.gif",
                        "image/webp" => "image.webp",
                        _ => "image.png"
                    };
                }

                string newUrl = await blobStorageService.UploadFileAsync(stream, fileName, contentType, profileContainer, cancellationToken);

                if (!string.IsNullOrEmpty(oldImageUrl))
                {
                    try
                    {
                        _ = await blobStorageService.DeleteFileAsync(oldImageUrl, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Failed to delete previous avatar blob {Url}", oldImageUrl);
                    }
                }

                await userService.UpdateUserImageAsync(userId, newUrl, cancellationToken);
                string? displayUrl = await blobStorageService.GetReadOnlySasUrlAsync(newUrl, BlobSasConstants.ReadOnlyImageValidity, cancellationToken);
                return Ok(new { url = displayUrl ?? newUrl, reference = newUrl });
            }
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "User not found");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error uploading avatar");
            return StatusCode(500, "An error occurred while uploading the avatar");
        }
    }

    [HttpPut("me")]
    [RequireMember]
    public async Task<ActionResult<PersonalDetailsResponse>> UpdatePersonalDetails(
        [FromBody] UpdatePersonalDetailsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return BadRequest("Request body is required");
        }

        try
        {
            PersonalDetail details = await userService.UpdatePersonalDetailsAsync(userContext.UserId, request.ToCommand(), cancellationToken);
            PersonalDetailsResponse response = details.ToPersonalDetailsResponse();
            if (BlobReference.IsBlobReference(response.Image))
                response.Image = await blobStorageService.GetReadOnlySasUrlAsync(response.Image, BlobSasConstants.ReadOnlyImageValidity, cancellationToken) ?? response.Image;
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "User not found");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating personal details");
            return StatusCode(500, "An error occurred while updating personal details");
        }
    }

    [HttpGet("me/notification-preferences")]
    [RequireMember]
    public async Task<ActionResult<NotificationPreferencesResponse>> GetNotificationPreferences(CancellationToken cancellationToken = default)
    {
        try
        {
            NotificationPreferences preferences = await userService.GetNotificationPreferencesAsync(userContext.UserId, cancellationToken);
            return Ok(preferences.ToNotificationPreferencesResponse());
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "User not found");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting notification preferences");
            return StatusCode(500, "An error occurred while retrieving notification preferences");
        }
    }

    [HttpPut("me/notification-preferences")]
    [RequireMember]
    public async Task<ActionResult<NotificationPreferencesResponse>> UpdateNotificationPreferences(
        [FromBody] UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return BadRequest("Request body is required");
        }

        try
        {
            NotificationPreferences preferences = await userService.UpdateNotificationPreferencesAsync(userContext.UserId, request.ToCommand(), cancellationToken);
            return Ok(preferences.ToNotificationPreferencesResponse());
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "User not found");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating notification preferences");
            return StatusCode(500, "An error occurred while updating notification preferences");
        }
    }

    [HttpPost("change-password")]
    [RequireMember]
    public async Task<ActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return BadRequest("Request body is required");
        }

        try
        {
            await userService.ChangePasswordAsync(userContext.UserId, request.ToCommand(), cancellationToken);
            return Ok();
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Invalid password change request");
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "User not found");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error changing password");
            return StatusCode(500, "An error occurred while changing password");
        }
    }

    [HttpGet("sessions")]
    [RequireMember]
    public async Task<ActionResult<List<UserSession>>> GetSessions(CancellationToken cancellationToken = default)
    {
        try
        {
            List<UserSession> sessions = await authService.GetUserSessionsAsync(userContext.UserId, cancellationToken);
            return Ok(sessions);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting sessions");
            return StatusCode(500, "An error occurred while retrieving sessions");
        }
    }

    [HttpDelete("sessions/{sessionToken}")]
    [RequireMember]
    public async Task<ActionResult> DeleteSession(
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return BadRequest("Session token is required");
        }

        try
        {
            await authService.DeleteSessionAsync(sessionToken, cancellationToken);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting session");
            return StatusCode(500, "An error occurred while deleting session");
        }
    }

    [HttpGet("check-email-available")]
    [RequireMember]
    public async Task<ActionResult<CheckEmailAvailableResponse>> CheckEmailAvailable(
        [FromQuery] string email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest("Email is required");
        }

        try
        {
            bool isAvailable = await userService.IsEmailAvailableAsync(email, userContext.UserId, cancellationToken);
            return Ok(new CheckEmailAvailableResponse { IsAvailable = isAvailable });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error checking email availability");
            return StatusCode(500, "An error occurred while checking email availability");
        }
    }

    [HttpDelete("me")]
    [RequireMember]
    public async Task<ActionResult> DeleteAccount(CancellationToken cancellationToken = default)
    {
        try
        {
            await userService.DeleteAccountAsync(userContext.UserId, cancellationToken);
            return Ok();
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Cannot delete account");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting account");
            return StatusCode(500, "An error occurred while deleting the account");
        }
    }

    [HttpPost("complete-onboarding")]
    [RequireMember]
    public async Task<ActionResult<CompleteOnboardingResponse>> CompleteOnboarding(
        [FromBody] CompleteOnboardingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return BadRequest("Request body is required");
        }

        try
        {
            string redirect = await userService.CompleteOnboardingAsync(
                userContext.UserId,
                request.ToCommand(),
                cancellationToken);
            return Ok(new CompleteOnboardingResponse { Redirect = redirect });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Invalid onboarding request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error completing onboarding");
            return StatusCode(500, "An error occurred while completing onboarding");
        }
    }
}
