using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class UpdateInvitationRequest
{
    public string Role { get; set; } = "MEMBER";
}
