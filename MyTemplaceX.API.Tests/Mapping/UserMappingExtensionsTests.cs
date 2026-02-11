using FluentAssertions;
using MyTemplaceX.API.Mapping;
using MyTemplaceX.Application.Users.Commands.ChangePassword;
using MyTemplaceX.Application.Users.Commands.CompleteOnboarding;
using MyTemplaceX.Application.Users.Commands.UpdateNotificationPreferences;
using MyTemplaceX.Application.Users.Commands.UpdatePersonalDetails;
using MyTemplaceX.Application.Users.Queries.GetPersonalDetails;
using MyTemplaceX.Contracts.Requests.Users;
using Xunit;

namespace MyTemplaceX.API.Tests.Mapping;

public class UserMappingExtensionsTests
{
    [Fact]
    public void ToPersonalDetailsResponse_WhenValidQuery_ReturnsMappedResponse()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        PersonalDetail query = new(id, "https://img.png", "John", "+123", "john@example.com");

        // Act
        MyTemplaceX.Contracts.Responses.Users.PersonalDetailsResponse result = query.ToPersonalDetailsResponse();

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(id);
        result.Image.Should().Be("https://img.png");
        result.Name.Should().Be("John");
        result.Phone.Should().Be("+123");
        result.Email.Should().Be("john@example.com");
    }

    [Fact]
    public void ToPersonalDetailsResponse_WhenQueryNull_ReturnsEmptyResponse()
    {
        // Arrange
        PersonalDetail? query = null;

        // Act
        MyTemplaceX.Contracts.Responses.Users.PersonalDetailsResponse result = query!.ToPersonalDetailsResponse();

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(default(Guid));
    }

    [Fact]
    public void ToNotificationPreferencesResponse_WhenValidQuery_ReturnsMappedResponse()
    {
        // Arrange
        NotificationPreferences query = new(true, false);

        // Act
        MyTemplaceX.Contracts.Responses.Users.NotificationPreferencesResponse result = query.ToNotificationPreferencesResponse();

        // Assert
        result.Should().NotBeNull();
        result.EnabledTaskAssignedToMe.Should().BeTrue();
        result.EnabledTaskAssignedToGroup.Should().BeFalse();
    }

    [Fact]
    public void ToNotificationPreferencesResponse_WhenQueryNull_ReturnsEmptyResponse()
    {
        // Arrange
        NotificationPreferences? query = null;

        // Act
        MyTemplaceX.Contracts.Responses.Users.NotificationPreferencesResponse result = query!.ToNotificationPreferencesResponse();

        // Assert
        result.Should().NotBeNull();
        result.EnabledTaskAssignedToMe.Should().BeFalse();
        result.EnabledTaskAssignedToGroup.Should().BeFalse();
    }

    [Fact]
    public void ToCommand_WhenUpdatePersonalDetailsRequest_ReturnsUpdatePersonalDetailsCommand()
    {
        // Arrange
        UpdatePersonalDetailsRequest request = new()
        {
            Name = "Jane",
            Phone = "+987",
            Image = "https://new.png"
        };

        // Act
        UpdatePersonalDetailsCommand result = request.ToCommand();

        // Assert
        result.Name.Should().Be("Jane");
        result.Phone.Should().Be("+987");
        result.Image.Should().Be("https://new.png");
    }

    [Fact]
    public void ToCommand_WhenChangePasswordRequest_ReturnsChangePasswordCommand()
    {
        // Arrange
        ChangePasswordRequest request = new()
        {
            CurrentPassword = "old123",
            NewPassword = "new456"
        };

        // Act
        ChangePasswordCommand result = request.ToCommand();

        // Assert
        result.CurrentPassword.Should().Be("old123");
        result.NewPassword.Should().Be("new456");
    }

    [Fact]
    public void ToCommand_WhenUpdateNotificationPreferencesRequest_ReturnsUpdateNotificationPreferencesCommand()
    {
        // Arrange
        UpdateNotificationPreferencesRequest request = new()
        {
            EnabledTaskAssignedToMe = true,
            EnabledTaskAssignedToGroup = true
        };

        // Act
        UpdateNotificationPreferencesCommand result = request.ToCommand();

        // Assert
        result.EnabledTaskAssignedToMe.Should().BeTrue();
        result.EnabledTaskAssignedToGroup.Should().BeTrue();
    }

    [Fact]
    public void ToCommand_WhenCompleteOnboardingRequestWithAllSteps_ReturnsCompleteOnboardingCommand()
    {
        // Arrange
        CompleteOnboardingRequest request = new()
        {
            ActiveSteps = ["profile", "organization"],
            ProfileStep = new ProfileStepRequest { Action = "complete", Name = "John", Phone = "+123" },
            OrganizationStep = new OrganizationStepRequest { Name = "Org", Slug = "org", Logo = "logo.png" },
            PendingInvitationsStep = new PendingInvitationsStepRequest { InvitationIds = [Guid.NewGuid()] },
            InviteTeamStep = new InviteTeamStepRequest
            {
                Invitations = [new InvitationItemRequest { Email = "a@b.com", Role = "MEMBER" }]
            }
        };

        // Act
        CompleteOnboardingCommand result = request.ToCommand();

        // Assert
        result.ActiveSteps.Should().HaveCount(2);
        result.ProfileStep.Should().NotBeNull();
        result.ProfileStep!.Name.Should().Be("John");
        result.OrganizationStep.Should().NotBeNull();
        result.OrganizationStep!.Name.Should().Be("Org");
        result.PendingInvitationsStep.Should().NotBeNull();
        result.PendingInvitationsStep!.InvitationIds.Should().HaveCount(1);
        result.InviteTeamStep.Should().NotBeNull();
        result.InviteTeamStep!.Invitations.Should().HaveCount(1);
    }

    [Fact]
    public void ToCommand_WhenCompleteOnboardingRequestWithNullSteps_ReturnsCommandWithNullSteps()
    {
        // Arrange
        CompleteOnboardingRequest request = new()
        {
            ActiveSteps = [],
            ProfileStep = null,
            OrganizationStep = null,
            PendingInvitationsStep = null,
            InviteTeamStep = null
        };

        // Act
        CompleteOnboardingCommand result = request.ToCommand();

        // Assert
        result.ProfileStep.Should().BeNull();
        result.OrganizationStep.Should().BeNull();
        result.PendingInvitationsStep.Should().BeNull();
        result.InviteTeamStep.Should().BeNull();
    }
}
