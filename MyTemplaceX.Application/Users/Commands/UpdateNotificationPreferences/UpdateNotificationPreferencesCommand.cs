namespace MyTemplaceX.Application.Users.Commands.UpdateNotificationPreferences;

public sealed record UpdateNotificationPreferencesCommand(
    bool EnabledTaskAssignedToMe,
    bool EnabledTaskAssignedToGroup);
