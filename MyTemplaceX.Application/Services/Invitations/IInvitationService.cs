using MyTemplaceX.Application.Invitations.Commands.CreateInvitation;
using MyTemplaceX.Application.Invitations.Commands.UpdateInvitation;
using MyTemplaceX.Application.Invitations.Queries.GetAcceptedInvitations;
using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Application.Services.Invitations;

public interface IInvitationService
{
    Task<Invitation?> GetInvitationByIdAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default);
    Task<Invitation?> GetInvitationByTokenAsync(Guid token, CancellationToken cancellationToken = default);
    Task<List<Invitation>> GetInvitationsByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> CanInviteAsync(string email, Guid organizationId, CancellationToken cancellationToken = default);
    Task<Invitation> CreateInvitationAsync(Guid organizationId, CreateInvitationCommand command, CancellationToken cancellationToken = default);
    Task<Invitation> UpdateInvitationAsync(Guid id, Guid organizationId, UpdateInvitationCommand command, CancellationToken cancellationToken = default);
    Task DeleteInvitationAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default);
    Task ResendInvitationAsync(Guid id, Guid organizationId, string organizationName, string invitedByEmail, string invitedByName, string dashboardUrl, CancellationToken cancellationToken = default);
    Task RevokeInvitationAsync(Guid id, Guid organizationId, string organizationName, string dashboardUrl, CancellationToken cancellationToken = default);
    Task<InvitationAccepted> AcceptInvitationAsync(Guid invitationId, Guid userId, string userEmail, CancellationToken cancellationToken = default);
}