using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class AcceptInvitationRequest
{
    public string? Email { get; set; }
}
