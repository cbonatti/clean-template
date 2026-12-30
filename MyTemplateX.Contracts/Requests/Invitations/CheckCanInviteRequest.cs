using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class CheckCanInviteRequest
{
    public string Email { get; set; } = string.Empty;
}
