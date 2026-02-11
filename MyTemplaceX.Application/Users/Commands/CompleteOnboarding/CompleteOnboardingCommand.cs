namespace MyTemplaceX.Application.Users.Commands.CompleteOnboarding;

public sealed record CompleteOnboardingCommand(
    IReadOnlyList<string> ActiveSteps,
    ProfileStepCommand? ProfileStep,
    OrganizationStepCommand? OrganizationStep,
    PendingInvitationsStepCommand? PendingInvitationsStep,
    InviteTeamStepCommand? InviteTeamStep);

public sealed record ProfileStepCommand(
    string Action,
    string? Image,
    string Name,
    string? Phone);

public sealed record OrganizationStepCommand(
    string Name,
    string Slug,
    string? Logo);

public sealed record PendingInvitationsStepCommand(List<Guid> InvitationIds);

public sealed record InviteTeamStepCommand(IReadOnlyList<InvitationItemCommand> Invitations);

public sealed record InvitationItemCommand(
    string? Email,
    string Role);
