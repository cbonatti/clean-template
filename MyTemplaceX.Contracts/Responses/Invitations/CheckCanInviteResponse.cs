using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Responses.Invitations;

[ExcludeFromCodeCoverage]
public class CheckCanInviteResponse
{
    public bool CanInvite { get; set; }
}
