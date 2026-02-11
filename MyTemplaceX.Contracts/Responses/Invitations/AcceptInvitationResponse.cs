using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Responses.Invitations;

[ExcludeFromCodeCoverage]
public class AcceptInvitationResponse
{
    public string OrganizationSlug { get; set; } = string.Empty;
    public Guid OrganizationId { get; set; }
    public string Role { get; set; } = "MEMBER";
}
