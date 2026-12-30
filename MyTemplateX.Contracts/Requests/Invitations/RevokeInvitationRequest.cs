using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class RevokeInvitationRequest
{
    public string? OrganizationName { get; set; }
}
