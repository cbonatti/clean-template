using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class AcceptInvitationRequest
{
    public string? Email { get; set; }
}
