using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Requests.Users;

[ExcludeFromCodeCoverage]
public class CompleteOnboardingRequest
{
    public List<string> ActiveSteps { get; set; } = new();
    public ProfileStepRequest? ProfileStep { get; set; }
    public OrganizationStepRequest? OrganizationStep { get; set; }
    public PendingInvitationsStepRequest? PendingInvitationsStep { get; set; }
    public InviteTeamStepRequest? InviteTeamStep { get; set; }
}

[ExcludeFromCodeCoverage]
public class ProfileStepRequest
{
    public string Action { get; set; } = string.Empty;
    public string? Image { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
}

[ExcludeFromCodeCoverage]
public class PendingInvitationsStepRequest
{
    public List<Guid> InvitationIds { get; set; } = new();
}

[ExcludeFromCodeCoverage]
public class InviteTeamStepRequest
{
    public List<InvitationItemRequest> Invitations { get; set; } = new();
}

[ExcludeFromCodeCoverage]
public class InvitationItemRequest
{
    public string? Email { get; set; }
    public string Role { get; set; } = "MEMBER";
}

[ExcludeFromCodeCoverage]
public class OrganizationStepRequest
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Logo { get; set; }
}
