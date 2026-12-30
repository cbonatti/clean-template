using MyTemplateX.Application.Invitations.Queries.GetAcceptedInvitations;

namespace MyTemplateX.Application.Services.Invitations;

public interface IInvitationAcceptanceService
{
    Task<InvitationAccepted> AcceptInvitationAsync(Guid invitationId, Guid userId, string userEmail, CancellationToken cancellationToken = default);
}
