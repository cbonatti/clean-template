namespace MyTemplaceX.Application.Invitations.Queries.GetAcceptedInvitations
{
    public sealed record InvitationAccepted(
        string OrganizationSlug,
        Guid OrganizationId,
        string Role
    );
}
