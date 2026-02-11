namespace MyTemplaceX.Application.Users.Queries.GetPersonalDetails
{
    public sealed record NotificationPreferences(
        bool EnabledTaskAssignedToMe,
        bool EnabledTaskAssignedToGroup
    );
}
