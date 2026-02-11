using MyTemplaceX.Application.Users.Commands.ChangePassword;
using MyTemplaceX.Application.Users.Commands.CompleteOnboarding;
using MyTemplaceX.Application.Users.Commands.UpdateNotificationPreferences;
using MyTemplaceX.Application.Users.Commands.UpdatePersonalDetails;
using MyTemplaceX.Application.Users.Queries.GetPersonalDetails;
using MyTemplaceX.Contracts.Requests.Users;
using MyTemplaceX.Contracts.Responses.Users;

namespace MyTemplaceX.API.Mapping;

public static class UserMappingExtensions
{
    // Application.Query -> Contracts.Response
    public static PersonalDetailsResponse ToPersonalDetailsResponse(this PersonalDetail query)
    {
        if (query == null)
        {
            return new PersonalDetailsResponse();
        }
        return new PersonalDetailsResponse
        {
            Id = query.Id,
            Image = query.Image,
            Name = query.Name,
            Phone = query.Phone,
            Email = query.Email
        };
    }

    // Application.Query -> Contracts.Response
    public static NotificationPreferencesResponse ToNotificationPreferencesResponse(this NotificationPreferences query)
    {
        if (query == null)
        {
            return new NotificationPreferencesResponse();
        }
        return new NotificationPreferencesResponse
        {
            EnabledTaskAssignedToMe = query.EnabledTaskAssignedToMe,
            EnabledTaskAssignedToGroup = query.EnabledTaskAssignedToGroup
        };
    }

    // Contracts.Request -> Application.Command
    public static UpdatePersonalDetailsCommand ToCommand(this UpdatePersonalDetailsRequest request)
    {
        return new UpdatePersonalDetailsCommand(
            request.Name,
            request.Phone,
            request.Image);
    }

    // Contracts.Request -> Application.Command
    public static ChangePasswordCommand ToCommand(this ChangePasswordRequest request)
    {
        return new ChangePasswordCommand(
            request.CurrentPassword,
            request.NewPassword);
    }

    // Contracts.Request -> Application.Command
    public static UpdateNotificationPreferencesCommand ToCommand(this UpdateNotificationPreferencesRequest request)
    {
        return new UpdateNotificationPreferencesCommand(
            request.EnabledTaskAssignedToMe,
            request.EnabledTaskAssignedToGroup);
    }

    // Contracts.Request -> Application.Command
    public static CompleteOnboardingCommand ToCommand(this CompleteOnboardingRequest request)
    {
        return new CompleteOnboardingCommand(
            request.ActiveSteps,
            request.ProfileStep != null
                ? new ProfileStepCommand(
                    request.ProfileStep.Action,
                    request.ProfileStep.Image,
                    request.ProfileStep.Name,
                    request.ProfileStep.Phone)
                : null,
            request.OrganizationStep != null
                ? new OrganizationStepCommand(
                    request.OrganizationStep.Name,
                    request.OrganizationStep.Slug,
                    request.OrganizationStep.Logo)
                : null,
            request.PendingInvitationsStep != null
                ? new PendingInvitationsStepCommand(
                    request.PendingInvitationsStep.InvitationIds)
                : null,
            request.InviteTeamStep != null
                ? new InviteTeamStepCommand(
                    request.InviteTeamStep.Invitations
                        .Select(i => new InvitationItemCommand(i.Email, i.Role))
                        .ToList())
                : null);
    }
}
