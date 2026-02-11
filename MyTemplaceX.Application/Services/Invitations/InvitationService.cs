using MyTemplaceX.Application.Abstractions.Email;
using MyTemplaceX.Application.Abstractions.Email.Templates;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Invitations.Commands.CreateInvitation;
using MyTemplaceX.Application.Invitations.Commands.UpdateInvitation;
using MyTemplaceX.Application.Invitations.Queries.GetAcceptedInvitations;
using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace MyTemplaceX.Application.Services.Invitations;

public class InvitationService(
    IInvitationRepository invitationRepository,
    IEmailSender emailSender,
    ILogger<InvitationService> logger,
    IOrganizationRepository organizationRepository,
    IUnitOfWork unitOfWork,
    IInvitationAcceptanceService invitationAcceptanceService) : IInvitationService
{
    public async Task<Invitation?> GetInvitationByIdAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await invitationRepository.GetInvitationByIdAsync(id, organizationId, cancellationToken);
    }

    public async Task<Invitation?> GetInvitationByTokenAsync(Guid token, CancellationToken cancellationToken = default)
    {
        return await invitationRepository.GetInvitationByTokenAsync(token, cancellationToken);
    }

    public async Task<List<Invitation>> GetInvitationsByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await invitationRepository.GetInvitationsByOrganizationIdAsync(organizationId, cancellationToken);
    }

    public async Task<bool> CanInviteAsync(string email, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await invitationRepository.CanInviteAsync(email, organizationId, cancellationToken);
    }

    public async Task<Invitation> CreateInvitationAsync(Guid organizationId, CreateInvitationCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        string email = command.Email.ToLowerInvariant();
        // Revoke old pending invitations for this email
        List<Invitation> existingInvitations = await invitationRepository.GetInvitationsByOrganizationIdAsync(organizationId, cancellationToken);
        Invitation? oldInvitation = existingInvitations.Find(i =>
            i.Email.Equals(email, StringComparison.OrdinalIgnoreCase) &&
            i.Status == "pending");

        if (oldInvitation != null)
        {
            Invitation revokeInvitation = new()
            {
                Id = oldInvitation.Id,
                OrganizationId = oldInvitation.OrganizationId,
                Token = oldInvitation.Token,
                Email = oldInvitation.Email,
                Role = oldInvitation.Role,
                Status = "revoked",
                LastSentAt = oldInvitation.LastSentAt,
                CreatedAt = oldInvitation.CreatedAt,
                UpdatedAt = DateTime.UtcNow
            };
            await invitationRepository.UpdateInvitationAsync(revokeInvitation, cancellationToken);
        }

        Invitation newInvitation = new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Token = Guid.NewGuid(),
            Email = command.Email,
            Role = command.Role,
            Status = "pending",
            LastSentAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        Invitation created = await invitationRepository.CreateInvitationAsync(newInvitation, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return created;
    }

    public async Task<Invitation> UpdateInvitationAsync(Guid id, Guid organizationId, UpdateInvitationCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        Invitation? existing = await invitationRepository.GetInvitationByIdAsync(id, organizationId, cancellationToken);
        if (existing == null)
        {
            throw new InvalidOperationException("Invitation not found");
        }

        existing.Role = command.Role;
        existing.OrganizationId = organizationId;

        Invitation updated = await invitationRepository.UpdateInvitationAsync(existing, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return updated;
    }

    public async Task DeleteInvitationAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default)
    {
        await invitationRepository.DeleteInvitationAsync(id, organizationId, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task ResendInvitationAsync(Guid id, Guid organizationId, string organizationName, string invitedByEmail, string invitedByName, string dashboardUrl, CancellationToken cancellationToken = default)
    {
        Invitation? invitation = await invitationRepository.GetInvitationByIdAsync(id, organizationId, cancellationToken);
        if (invitation == null)
        {
            throw new InvalidOperationException("Invitation not found");
        }

        if (invitation.Status == "accepted")
        {
            throw new InvalidOperationException("Invitation already accepted");
        }
        else if (invitation.Status == "revoked")
        {
            throw new InvalidOperationException("Invitation was revoked");
        }

        // Send invitation email
        string inviteLink = $"{dashboardUrl}/invitations/request/{invitation.Token}";
        string appName = "Maestro";

        string htmlBody = EmailTemplateBuilder.BuildInvitationEmailHtml(appName, organizationName, invitedByName, invitedByEmail, inviteLink);

        await emailSender.SendEmailAsync(
            invitation.Email,
            "Organization invitation",
            htmlBody,
            cancellationToken: cancellationToken
        );

        invitation.LastSentAt = DateTime.UtcNow;
        invitation.UpdatedAt = DateTime.UtcNow;

        await invitationRepository.UpdateInvitationAsync(invitation, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task RevokeInvitationAsync(Guid id, Guid organizationId, string organizationName, string dashboardUrl, CancellationToken cancellationToken = default)
    {
        Invitation? invitation = await invitationRepository.GetInvitationByIdAsync(id, organizationId, cancellationToken);
        if (invitation == null)
        {
            throw new InvalidOperationException("Invitation not found");
        }

        bool wasPending = invitation.Status == "pending";

        Invitation revokeInvitation = new()
        {
            Id = invitation.Id,
            OrganizationId = invitation.OrganizationId,
            Token = invitation.Token,
            Email = invitation.Email,
            Role = invitation.Role,
            Status = "revoked",
            LastSentAt = invitation.LastSentAt,
            CreatedAt = invitation.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        await invitationRepository.UpdateInvitationAsync(revokeInvitation, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        // Send revoked email if it was pending
        if (wasPending)
        {
            string appName = "Maestro";
            string htmlBody = EmailTemplateBuilder.BuildRevokedInvitationEmailHtml(appName, organizationName);

            await emailSender.SendEmailAsync(
                invitation.Email,
                "Invitation revoked",
                htmlBody,
                cancellationToken: cancellationToken
            );
        }
    }

    public async Task<InvitationAccepted> AcceptInvitationAsync(Guid invitationId, Guid userId, string userEmail, CancellationToken cancellationToken = default)
    {
        return await invitationAcceptanceService.AcceptInvitationAsync(invitationId, userId, userEmail, cancellationToken);
    }
}