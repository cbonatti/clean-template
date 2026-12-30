namespace MyTemplateX.Application.Users.Queries.GetPersonalDetails
{
    public sealed record NotificationPreferences(
        bool EnabledTaskAssignedToMe,
        bool EnabledTaskAssignedToGroup
    );
}
