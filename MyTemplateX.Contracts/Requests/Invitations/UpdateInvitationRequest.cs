using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class UpdateInvitationRequest
{
    public string Role { get; set; } = "MEMBER";
}
