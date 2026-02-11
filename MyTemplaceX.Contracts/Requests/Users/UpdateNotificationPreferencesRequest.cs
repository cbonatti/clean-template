using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Requests.Users;

[ExcludeFromCodeCoverage]
public class UpdateNotificationPreferencesRequest
{
    public bool EnabledTaskAssignedToMe { get; set; }
    public bool EnabledTaskAssignedToGroup { get; set; }
}
