using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Infrastructure.Persistence.Repositories;

[ExcludeFromCodeCoverage]
public class InvitationRepository(ApplicationDbContext context) : IInvitationRepository
{
    public async Task<Invitation?> GetInvitationByIdAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default)
    {
        Invitation? invitation = await context.Invitations
            .Where(i => i.Id == id && i.OrganizationId == organizationId)
            .FirstOrDefaultAsync(cancellationToken);

        return invitation;
    }

    public async Task<Invitation?> GetInvitationByIdWithoutOrgCheckAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Invitation? invitation = await context.Invitations
            .Where(i => i.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        return invitation;
    }

    public async Task<Invitation?> GetInvitationByTokenAsync(Guid token, CancellationToken cancellationToken = default)
    {
        Invitation? invitation = await context.Invitations
            .Where(i => i.Token == token)
            .FirstOrDefaultAsync(cancellationToken);

        return invitation;
    }

    public async Task<List<Invitation>> GetInvitationsByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await context.Invitations
            .Where(i => i.OrganizationId == organizationId && i.Status != "accepted")
            .OrderBy(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> CanInviteAsync(string email, Guid organizationId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);
        string normalizedEmail = email.ToLowerInvariant();

        // Check if user is already a member
        bool isMember = await context.Memberships
            .Join(
                context.Users,
                m => m.UserId,
                u => u.Id,
                (m, u) => new { m.OrganizationId, u.Email }
            )
            .AnyAsync(x => x.OrganizationId == organizationId && x.Email != null && EF.Functions.ILike(x.Email!, normalizedEmail), cancellationToken);

        if (isMember)
        {
            return false;
        }

        // Check if there's already a pending invitation
        bool hasPendingInvitation = await context.Invitations
            .AnyAsync(i => i.OrganizationId == organizationId &&
                          EF.Functions.ILike(i.Email!, normalizedEmail) &&
                          i.Status == "pending", cancellationToken);

        return !hasPendingInvitation;
    }

    public async Task<Invitation> CreateInvitationAsync(Invitation invitation, CancellationToken cancellationToken = default)
    {
        context.Invitations.Add(invitation);
        return invitation;
    }

    public async Task<Invitation> UpdateInvitationAsync(Invitation invitation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(invitation);
        Invitation? existing = await context.Invitations.FindAsync([invitation.Id], cancellationToken);
        if (existing == null)
        {
            throw new InvalidOperationException("Invitation not found");
        }

        existing.Role = invitation.Role;
        existing.Status = invitation.Status;
        existing.LastSentAt = invitation.LastSentAt;
        existing.UpdatedAt = invitation.UpdatedAt;

        return existing;
    }

    public async Task DeleteInvitationAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default)
    {
        Invitation? invitation = await context.Invitations
            .FirstOrDefaultAsync(i => i.Id == id && i.OrganizationId == organizationId, cancellationToken);

        if (invitation != null)
        {
            context.Invitations.Remove(invitation);
        }
    }

    public async Task DeleteInvitationsByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        string normalizedEmail = email.ToLowerInvariant();
        List<Invitation> invitations = await context.Invitations
            .Where(i => i.Email.ToLowerInvariant() == normalizedEmail)
            .ToListAsync(cancellationToken);

        if (invitations.Count > 0)
        {
            context.Invitations.RemoveRange(invitations);
        }
    }

    public async Task<Invitation?> GetPendingInvitationByIdAndEmailAsync(Guid invitationId, string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        string normalizedEmail = email.ToLowerInvariant();
        Invitation? invitation = await context.Invitations
            .Where(i => i.Id == invitationId &&
                       i.Email.ToLowerInvariant() == normalizedEmail &&
                       i.Status == "pending")
            .FirstOrDefaultAsync(cancellationToken);

        return invitation;
    }

    public async Task UpdateInvitationStatusAsync(Guid invitationId, string status, CancellationToken cancellationToken = default)
    {
        Invitation? invitation = await context.Invitations.FindAsync([invitationId], cancellationToken);
        if (invitation != null)
        {
            invitation.Status = status;
            invitation.UpdatedAt = DateTime.UtcNow;
        }
    }
}
