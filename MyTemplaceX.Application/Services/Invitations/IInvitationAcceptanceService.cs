using MyTemplaceX.Application.Invitations.Queries.GetAcceptedInvitations;

namespace MyTemplaceX.Application.Services.Invitations;

public interface IInvitationAcceptanceService
{
    Task<InvitationAccepted> AcceptInvitationAsync(Guid invitationId, Guid userId, string userEmail, CancellationToken cancellationToken = default);
}
