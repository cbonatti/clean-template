using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class RevokeInvitationRequest
{
    public string? OrganizationName { get; set; }
}
