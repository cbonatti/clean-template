using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class ResendInvitationRequest
{
    public string? OrganizationName { get; set; }
    public string? InvitedByEmail { get; set; }
    public string? InvitedByName { get; set; }
}
