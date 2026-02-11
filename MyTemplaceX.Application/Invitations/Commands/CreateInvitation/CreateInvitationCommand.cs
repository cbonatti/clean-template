namespace MyTemplaceX.Application.Invitations.Commands.CreateInvitation;

public sealed record CreateInvitationCommand(
    string Email,
    string Role);
