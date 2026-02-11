using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Invitations.Queries.GetAcceptedInvitations;
using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace MyTemplaceX.Application.Services.Invitations;

public class InvitationAcceptanceService(
    IInvitationRepository invitationRepository,
    IUserRepository userRepository,
    IOrganizationRepository organizationRepository,
    IMembershipRepository membershipRepository,
    IUnitOfWork unitOfWork,
    ILogger<InvitationAcceptanceService> logger) : IInvitationAcceptanceService
{
    public async Task<InvitationAccepted> AcceptInvitationAsync(Guid invitationId, Guid userId, string userEmail, CancellationToken cancellationToken = default)
    {
        User? user = await userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException("User account not found. Please create an account first before accepting the invitation.");
        }

        Invitation? invitation = await invitationRepository.GetInvitationByIdWithoutOrgCheckAsync(invitationId, cancellationToken);
        if (invitation == null)
        {
            throw new InvalidOperationException("Invitation not found. It may have been deleted.");
        }

        if (invitation.Status == "revoked")
        {
            throw new InvalidOperationException("This invitation has been revoked by the organization.");
        }
        else if (invitation.Status == "accepted")
        {
            throw new InvalidOperationException("This invitation has already been accepted.");
        }

        string normalizedInvitationEmail = invitation.Email.ToLowerInvariant();
        string normalizedUserEmail = userEmail.ToLowerInvariant();
        if (!normalizedInvitationEmail.Equals(normalizedUserEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The invitation was sent to a different email address. Please sign in with the email address that received the invitation.");
        }

        if (!string.Equals(user.Email, normalizedInvitationEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Your account email does not match the invitation. Please sign in with the correct account.");
        }

        string? slug = await organizationRepository.GetSlugAsync(invitation.OrganizationId, cancellationToken);
        if (slug == null)
        {
            throw new InvalidOperationException("Organization not found");
        }

        await unitOfWork.ExecuteAsync(async () =>
        {
            logger.LogDebug("Update invitation {InvitationId} to accepted", invitationId);
            await invitationRepository.UpdateInvitationStatusAsync(invitationId, "accepted", cancellationToken);
            Membership? existingMembership = await membershipRepository.GetMembershipAsync(userId, invitation.OrganizationId, cancellationToken);
            if (existingMembership == null)
            {
                Membership membership = new()
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = invitation.OrganizationId,
                    UserId = userId,
                    Role = invitation.Role,
                    IsOwner = false,
                    CreatedAt = DateTime.UtcNow
                };
                logger.LogDebug("Create membership for user {UserEmail}", userEmail);
                await membershipRepository.CreateMembershipAsync(membership, cancellationToken);
            }
        }, cancellationToken);

        return new InvitationAccepted(slug, invitation.OrganizationId, invitation.Role);
    }
}
