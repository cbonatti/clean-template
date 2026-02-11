using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Responses.Users;

[ExcludeFromCodeCoverage]
public class NotificationPreferencesResponse
{
    public bool EnabledTaskAssignedToMe { get; set; }
    public bool EnabledTaskAssignedToGroup { get; set; }
}
