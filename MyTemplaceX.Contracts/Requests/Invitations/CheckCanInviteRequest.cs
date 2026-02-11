using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Requests.Invitations;

[ExcludeFromCodeCoverage]
public class CheckCanInviteRequest
{
    public string Email { get; set; } = string.Empty;
}
