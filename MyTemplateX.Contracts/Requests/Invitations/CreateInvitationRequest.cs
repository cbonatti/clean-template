using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class CreateInvitationRequest
{
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "MEMBER";
}
