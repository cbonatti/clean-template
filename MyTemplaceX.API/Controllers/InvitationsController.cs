using MyTemplaceX.API.Attributes;
using MyTemplaceX.API.Mapping;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Invitations;
using MyTemplaceX.Contracts.Requests.Invitations;
using MyTemplaceX.Contracts.Responses.Invitations;
using MyTemplaceX.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace MyTemplaceX.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvitationsController(
    IInvitationService invitationService,
    IOrganizationRepository organizationRepository,
    IUserRepository userRepository,
    IUserContext userContext,
    ILogger<InvitationsController> logger,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    [RequireAdmin]
    public async Task<ActionResult<List<InvitationResponse>>> GetInvitations(CancellationToken cancellationToken = default)
    {
        try
        {
            List<Invitation> invitations = await invitationService.GetInvitationsByOrganizationIdAsync(userContext.OrganizationId, cancellationToken);
            return Ok(invitations.ConvertAll(i => i.ToInvitationResponse()));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting invitations for organization {OrganizationId}", userContext.OrganizationId);
            return StatusCode(500, "An error occurred while retrieving invitations");
        }
    }

    [HttpGet("{id}")]
    [RequireAdmin]
    public async Task<ActionResult<InvitationResponse>> GetInvitation(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        try
        {
            Invitation? invitation = await invitationService.GetInvitationByIdAsync(id, userContext.OrganizationId, cancellationToken);
            if (invitation == null)
            {
                return NotFound();
            }
            return Ok(invitation.ToInvitationResponse());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting invitation {InvitationId} for organization {OrganizationId}", id, userContext.OrganizationId);
            return StatusCode(500, "An error occurred while retrieving the invitation");
        }
    }

    [HttpGet("token/{token}")]
    public async Task<ActionResult<InvitationResponse>> GetInvitationByToken(Guid token, CancellationToken cancellationToken = default)
    {
        if (token == Guid.Empty)
        {
            return BadRequest("token is required");
        }

        try
        {
            Invitation? invitation = await invitationService.GetInvitationByTokenAsync(token, cancellationToken);
            if (invitation == null)
            {
                return NotFound();
            }
            Organization? organization = await organizationRepository.GetOrganizationByIdAsync(invitation.OrganizationId, cancellationToken);
            return Ok(invitation.ToInvitationResponse(organization?.Name));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting invitation by token {Token}", token);
            return StatusCode(500, "An error occurred while retrieving the invitation");
        }
    }

    [HttpPost("check-can-invite")]
    [RequireAdmin]
    public async Task<ActionResult<CheckCanInviteResponse>> CheckCanInvite([FromBody] CheckCanInviteRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest("Email is required");
        }

        try
        {
            bool canInvite = await invitationService.CanInviteAsync(request.Email, userContext.OrganizationId, cancellationToken);
            return Ok(new CheckCanInviteResponse { CanInvite = canInvite });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error checking if can invite {Email} for organization {OrganizationId}", request.Email, userContext.OrganizationId);
            return StatusCode(500, "An error occurred while checking invitation eligibility");
        }
    }

    [HttpPost]
    [RequireAdmin]
    public async Task<ActionResult<InvitationResponse>> CreateInvitation([FromBody] CreateInvitationRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return BadRequest("Request body is required");
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest("Email is required");
        }

        try
        {
            Invitation invitation = await invitationService.CreateInvitationAsync(userContext.OrganizationId, request.ToCommand(), cancellationToken);
            return CreatedAtAction(nameof(GetInvitation), new { id = invitation.Id }, invitation.ToInvitationResponse());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating invitation for organization {OrganizationId}", userContext.OrganizationId);
            return StatusCode(500, "An error occurred while creating the invitation");
        }
    }

    [HttpPut("{id}")]
    [RequireAdmin]
    public async Task<ActionResult<InvitationResponse>> UpdateInvitation(Guid id, [FromBody] UpdateInvitationRequest request, CancellationToken cancellationToken = default)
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
            Invitation invitation = await invitationService.UpdateInvitationAsync(id, userContext.OrganizationId, request.ToCommand(), cancellationToken);
            return Ok(invitation.ToInvitationResponse());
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
            logger.LogError(ex, "Error updating invitation {InvitationId} for organization {OrganizationId}", id, userContext.OrganizationId);
            return StatusCode(500, "An error occurred while updating the invitation");
        }
    }

    [HttpPost("{id}/resend")]
    [RequireAdmin]
    public async Task<IActionResult> ResendInvitation(Guid id, [FromBody] ResendInvitationRequest? request, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        try
        {
            string dashboardUrl = configuration["App:DashboardUrl"]
                ?? Environment.GetEnvironmentVariable("App__DashboardUrl")
                ?? "https://www.maestroflow.com.br";

            // Get organization name
            Organization? organization = await organizationRepository.GetOrganizationByIdAsync(userContext.OrganizationId, cancellationToken);
            string organizationName = request?.OrganizationName ?? organization?.Name ?? "Organization";

            // Get user email and name
            User? user = await userRepository.GetUserByIdAsync(userContext.UserId, cancellationToken);
            string invitedByEmail = request?.InvitedByEmail ?? user?.Email ?? "";
            string invitedByName = request?.InvitedByName ?? userContext.UserName ?? user?.Name ?? "";

            await invitationService.ResendInvitationAsync(
                id,
                userContext.OrganizationId,
                organizationName,
                invitedByEmail,
                invitedByName,
                dashboardUrl,
                cancellationToken);

            return Ok(new { message = "Invitation resent successfully" });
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
            logger.LogError(ex, "Error resending invitation {InvitationId} for organization {OrganizationId}", id, userContext.OrganizationId);
            return StatusCode(500, "An error occurred while resending the invitation");
        }
    }

    [HttpPost("{id}/revoke")]
    [RequireAdmin]
    public async Task<IActionResult> RevokeInvitation(Guid id, [FromBody] RevokeInvitationRequest? request, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        try
        {
            string dashboardUrl = configuration["App:DashboardUrl"]
                ?? Environment.GetEnvironmentVariable("App__DashboardUrl")
                ?? "https://www.maestroflow.com.br";

            // Get organization name
            Organization? organization = await organizationRepository.GetOrganizationByIdAsync(userContext.OrganizationId, cancellationToken);
            string organizationName = request?.OrganizationName ?? organization?.Name ?? "Organization";

            await invitationService.RevokeInvitationAsync(
                id,
                userContext.OrganizationId,
                organizationName,
                dashboardUrl,
                cancellationToken);

            return Ok(new { message = "Invitation revoked successfully" });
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
            logger.LogError(ex, "Error revoking invitation {InvitationId} for organization {OrganizationId}", id, userContext.OrganizationId);
            return StatusCode(500, "An error occurred while revoking the invitation");
        }
    }

    [HttpDelete("{id}")]
    [RequireAdmin]
    public async Task<IActionResult> DeleteInvitation(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("id is required");
        }

        try
        {
            await invitationService.DeleteInvitationAsync(id, userContext.OrganizationId, cancellationToken);
            return NoContent();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting invitation {InvitationId} for organization {OrganizationId}", id, userContext.OrganizationId);
            return StatusCode(500, "An error occurred while deleting the invitation");
        }
    }

    [HttpPost("{id}/accept")]
    public async Task<ActionResult<AcceptInvitationResponse>> AcceptInvitation(Guid id, [FromBody] AcceptInvitationRequest? request, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new { error = "Invitation ID is required" });
        }

        try
        {
            logger.LogInformation(
                "AcceptInvitation called: InvitationId={InvitationId}, RequestEmail={RequestEmail}, ContextUserId={ContextUserId}",
                id, request?.Email ?? "(null)", userContext.UserId);

            // Validate user context
            if (userContext.UserId == Guid.Empty)
            {
                logger.LogWarning("AcceptInvitation failed: No authenticated user");
                return Unauthorized(new { error = "Authentication required" });
            }

            // Get user email from request or from user context
            string userEmail = request?.Email ?? "";
            if (string.IsNullOrWhiteSpace(userEmail))
            {
                logger.LogInformation("Email not in request, looking up user by ID: {UserId}", userContext.UserId);
                User? user = await userRepository.GetUserByIdAsync(userContext.UserId, cancellationToken);
                userEmail = user?.Email ?? "";
                logger.LogInformation("User lookup result: Found={Found}, Email={Email}", user != null, userEmail);
            }

            if (string.IsNullOrWhiteSpace(userEmail))
            {
                logger.LogWarning("AcceptInvitation failed: No email available. ContextUserId={UserId}", userContext.UserId);
                return BadRequest(new { error = "User email is required. Please sign out and sign in again." });
            }

            Application.Invitations.Queries.GetAcceptedInvitations.InvitationAccepted result = await invitationService.AcceptInvitationAsync(
                id,
                userContext.UserId,
                userEmail,
                cancellationToken);

            return Ok(result.ToAcceptInvitationResponse());
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "AcceptInvitation InvalidOperation: {Message}", ex.Message);
            if (ex.Message.Contains("not found"))
            {
                return NotFound(new { error = ex.Message });
            }
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error accepting invitation {InvitationId}", id);
            return StatusCode(500, new { error = "An error occurred while accepting the invitation" });
        }
    }
}
