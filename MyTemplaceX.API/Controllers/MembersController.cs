using MyTemplaceX.API.Attributes;
using MyTemplaceX.API.Mapping;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Abstractions.Blob;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember;
using MyTemplaceX.Contracts.Requests.Members;
using MyTemplaceX.Contracts.Responses.Members;
using MyTemplaceX.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace MyTemplaceX.API.Controllers;

[ApiController]
[Route("api/organizations/{organizationId}/members")]
public class MembersController(
    IMembershipRepository membershipRepository,
    IUserContext userContext,
    IBlobStorageService blobStorageService,
    ILogger<MembersController> logger) : ControllerBase
{
    private static readonly TimeSpan MemberImageSasValidity = TimeSpan.FromMinutes(15);
    [HttpGet]
    [RequireMember]
    public async Task<ActionResult<List<MemberResponse>>> GetMembers(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty)
        {
            return BadRequest("organizationId is required");
        }

        try
        {
            // Verify user has access to this organization
            bool isMember = await membershipRepository.IsUserMemberOfOrganizationAsync(
                userContext.UserId,
                organizationId,
                cancellationToken);
            if (!isMember)
            {
                return Forbid("You do not have access to this organization");
            }

            List<MemberUser> members = await membershipRepository.GetOrganizationMembersAsync(
                organizationId,
                cancellationToken);
            List<MemberResponse> list = [];
            foreach (MemberUser m in members)
            {
                MemberResponse r = m.ToMemberResponse();
                if (BlobReference.IsBlobReference(r.Image))
                    r.Image = await blobStorageService.GetReadOnlySasUrlAsync(r.Image, MemberImageSasValidity, cancellationToken) ?? r.Image;
                list.Add(r);
            }
            return Ok(list);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting members for organization {OrganizationId}", organizationId);
            return StatusCode(500, "An error occurred while retrieving members");
        }
    }

    [HttpPut("{userId}/role")]
    [RequireAdmin]
    public async Task<ActionResult> ChangeRole(
        Guid organizationId,
        Guid userId,
        [FromBody] ChangeRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty)
        {
            return BadRequest("organizationId is required");
        }

        if (userId == Guid.Empty)
        {
            return BadRequest("userId is required");
        }

        if (request == null || string.IsNullOrWhiteSpace(request.Role))
        {
            return BadRequest("Role is required");
        }

        try
        {
            // Verify user has access to this organization
            bool isMember = await membershipRepository.IsUserMemberOfOrganizationAsync(
                userContext.UserId,
                organizationId,
                cancellationToken);
            if (!isMember)
            {
                return Forbid("You do not have access to this organization");
            }

            // Check if target user is a member
            Membership? membership = await membershipRepository.GetMembershipAsync(userId, organizationId, cancellationToken);
            if (membership == null)
            {
                return NotFound("Membership not found");
            }

            if (membership.IsOwner)
            {
                return BadRequest("Owners have to be admin");
            }

            // Check if current user is super admin (for superAdmin role)
            if (request.Role == "superAdmin")
            {
                bool isSuperAdmin = await membershipRepository.IsSuperAdminAsync(userContext.UserId, cancellationToken);
                if (!isSuperAdmin)
                {
                    return Forbid("Only super admins can set super admin role");
                }
            }

            await membershipRepository.UpdateMembershipRoleAsync(userId, organizationId, request.Role, cancellationToken);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error changing role for user {UserId} in organization {OrganizationId}", userId, organizationId);
            return StatusCode(500, "An error occurred while changing role");
        }
    }

    [HttpDelete("{userId}")]
    [RequireAdmin]
    public async Task<ActionResult> RemoveMember(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty)
        {
            return BadRequest("organizationId is required");
        }

        if (userId == Guid.Empty)
        {
            return BadRequest("userId is required");
        }

        try
        {
            // Verify user has access to this organization
            bool isMember = await membershipRepository.IsUserMemberOfOrganizationAsync(
                userContext.UserId,
                organizationId,
                cancellationToken);
            if (!isMember)
            {
                return Forbid("You do not have access to this organization");
            }

            // Check if user is removing themselves or is admin
            bool isLeaving = userContext.UserId == userId;
            if (!isLeaving)
            {
                bool isAdmin = await membershipRepository.IsAdminAsync(userContext.UserId, organizationId, cancellationToken);
                bool isSuperAdmin = await membershipRepository.IsSuperAdminAsync(userContext.UserId, cancellationToken);
                if (!isAdmin && !isSuperAdmin)
                {
                    return Forbid("Insufficient permissions");
                }
            }

            // Check if target user is a member
            Membership? membership = await membershipRepository.GetMembershipAsync(userId, organizationId, cancellationToken);
            if (membership == null)
            {
                return NotFound("Membership not found");
            }

            if (membership.IsOwner)
            {
                return BadRequest("Owners cannot be removed");
            }

            await membershipRepository.DeleteMembershipAsync(userId, organizationId, cancellationToken);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing member {UserId} from organization {OrganizationId}", userId, organizationId);
            return StatusCode(500, "An error occurred while removing member");
        }
    }

    [HttpPost("transfer-ownership")]
    [RequireAdmin]
    public async Task<ActionResult> TransferOwnership(
        Guid organizationId,
        [FromBody] TransferOwnershipRequest request,
        CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty)
        {
            return BadRequest("organizationId is required");
        }

        if (request == null || request.TargetId == Guid.Empty)
        {
            return BadRequest("Target user ID is required");
        }

        if (userContext.UserId == request.TargetId)
        {
            return BadRequest("You can't transfer ownership to yourself");
        }

        try
        {
            // Verify current user is owner
            bool isOwner = await membershipRepository.IsOwnerAsync(userContext.UserId, organizationId, cancellationToken);
            if (!isOwner)
            {
                return Forbid("Only owners can transfer ownership");
            }

            // Verify target user is admin
            bool targetIsAdmin = await membershipRepository.IsAdminAsync(request.TargetId, organizationId, cancellationToken);
            if (!targetIsAdmin)
            {
                return BadRequest("Only admins can become owners");
            }

            // Verify target user is a member
            Membership? targetMembership = await membershipRepository.GetMembershipAsync(request.TargetId, organizationId, cancellationToken);
            if (targetMembership == null)
            {
                return NotFound("Target user is not a member of this organization");
            }

            await membershipRepository.UpdateOwnershipAsync(userContext.UserId, request.TargetId, organizationId, cancellationToken);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error transferring ownership in organization {OrganizationId}", organizationId);
            return StatusCode(500, "An error occurred while transferring ownership");
        }
    }
}
