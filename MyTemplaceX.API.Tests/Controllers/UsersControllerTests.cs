using FluentAssertions;
using MyTemplaceX.API.Controllers;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Auth.Queries.GetSession;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Users;
using MyTemplaceX.Application.Users.Commands.ChangePassword;
using MyTemplaceX.Application.Users.Commands.CompleteOnboarding;
using MyTemplaceX.Application.Users.Commands.UpdateNotificationPreferences;
using MyTemplaceX.Application.Users.Commands.UpdatePersonalDetails;
using MyTemplaceX.Application.Users.Queries.GetPersonalDetails;
using MyTemplaceX.Contracts.Requests.Users;
using MyTemplaceX.Contracts.Responses.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.API.Tests.Controllers;

public class UsersControllerTests
{
    private readonly Mock<IUserService> _mockUserService;
    private readonly Mock<IAuthenticationService> _mockAuthService;
    private readonly Mock<IUserContext> _mockUserContext;
    private readonly Mock<IBlobStorageService> _mockBlobStorageService;
    private readonly IConfiguration _configuration;
    private readonly Mock<ILogger<UsersController>> _mockLogger;
    private readonly UsersController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public UsersControllerTests()
    {
        _mockUserService = new Mock<IUserService>();
        _mockAuthService = new Mock<IAuthenticationService>();
        _mockUserContext = new Mock<IUserContext>();
        _mockBlobStorageService = new Mock<IBlobStorageService>();
        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AzureStorage:ProfileImagesContainer"] = "profile-images"
            })
            .Build();
        _mockLogger = new Mock<ILogger<UsersController>>();
        _mockUserContext.Setup(c => c.UserId).Returns(_userId);

        _controller = new UsersController(
            _mockUserService.Object,
            _mockAuthService.Object,
            _mockUserContext.Object,
            _mockBlobStorageService.Object,
            _configuration,
            _mockLogger.Object);
    }

    #region GetPersonalDetails

    [Fact]
    public async Task GetPersonalDetails_WhenFound_ReturnsOk()
    {
        PersonalDetail details = new(_userId, null, "Test User", "1234567890", "test@example.com");
        _mockUserService.Setup(s => s.GetPersonalDetailsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(details);

        ActionResult<PersonalDetailsResponse> result = await _controller.GetPersonalDetails();

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        PersonalDetailsResponse returned = okResult.Value.Should().BeOfType<PersonalDetailsResponse>().Subject;
        returned.Id.Should().Be(_userId);
        returned.Name.Should().Be("Test User");
        returned.Email.Should().Be("test@example.com");
    }

    [Fact]
    public async Task GetPersonalDetails_WhenUserNotFound_ReturnsNotFound()
    {
        _mockUserService.Setup(s => s.GetPersonalDetailsAsync(_userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("User not found"));

        ActionResult<PersonalDetailsResponse> result = await _controller.GetPersonalDetails();

        NotFoundObjectResult notFound = result.Result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFound.Value.Should().NotBeNull();
        notFound.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task GetPersonalDetails_WhenExceptionThrown_ReturnsInternalServerError()
    {
        _mockUserService.Setup(s => s.GetPersonalDetailsAsync(_userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<PersonalDetailsResponse> result = await _controller.GetPersonalDetails();

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while retrieving personal details");
    }

    #endregion

    #region UpdatePersonalDetails

    [Fact]
    public async Task UpdatePersonalDetails_WithValidRequest_ReturnsOk()
    {
        UpdatePersonalDetailsRequest request = new() { Name = "Updated Name", Phone = "999", Image = null };
        PersonalDetail details = new(_userId, null, "Updated Name", "999", "test@example.com");
        _mockUserService.Setup(s => s.UpdatePersonalDetailsAsync(_userId, It.IsAny<UpdatePersonalDetailsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(details);

        ActionResult<PersonalDetailsResponse> result = await _controller.UpdatePersonalDetails(request);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        PersonalDetailsResponse returned = okResult.Value.Should().BeOfType<PersonalDetailsResponse>().Subject;
        returned.Name.Should().Be("Updated Name");
        _mockUserService.Verify(s => s.UpdatePersonalDetailsAsync(_userId, It.IsAny<UpdatePersonalDetailsCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdatePersonalDetails_WithNullRequest_ReturnsBadRequest()
    {
        ActionResult<PersonalDetailsResponse> result = await _controller.UpdatePersonalDetails(null!);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task UpdatePersonalDetails_WhenUserNotFound_ReturnsNotFound()
    {
        UpdatePersonalDetailsRequest request = new() { Name = "Updated" };
        _mockUserService.Setup(s => s.UpdatePersonalDetailsAsync(_userId, It.IsAny<UpdatePersonalDetailsCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("User not found"));

        ActionResult<PersonalDetailsResponse> result = await _controller.UpdatePersonalDetails(request);

        NotFoundObjectResult notFound = result.Result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFound.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task UpdatePersonalDetails_WhenExceptionThrown_ReturnsInternalServerError()
    {
        UpdatePersonalDetailsRequest request = new() { Name = "Updated" };
        _mockUserService.Setup(s => s.UpdatePersonalDetailsAsync(_userId, It.IsAny<UpdatePersonalDetailsCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<PersonalDetailsResponse> result = await _controller.UpdatePersonalDetails(request);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while updating personal details");
    }

    #endregion

    #region GetNotificationPreferences

    [Fact]
    public async Task GetNotificationPreferences_WhenFound_ReturnsOk()
    {
        NotificationPreferences prefs = new(true, false);
        _mockUserService.Setup(s => s.GetNotificationPreferencesAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(prefs);

        ActionResult<NotificationPreferencesResponse> result = await _controller.GetNotificationPreferences();

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        NotificationPreferencesResponse returned = okResult.Value.Should().BeOfType<NotificationPreferencesResponse>().Subject;
        returned.EnabledTaskAssignedToMe.Should().BeTrue();
        returned.EnabledTaskAssignedToGroup.Should().BeFalse();
    }

    [Fact]
    public async Task GetNotificationPreferences_WhenUserNotFound_ReturnsNotFound()
    {
        _mockUserService.Setup(s => s.GetNotificationPreferencesAsync(_userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("User not found"));

        ActionResult<NotificationPreferencesResponse> result = await _controller.GetNotificationPreferences();

        NotFoundObjectResult notFound = result.Result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFound.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task GetNotificationPreferences_WhenExceptionThrown_ReturnsInternalServerError()
    {
        _mockUserService.Setup(s => s.GetNotificationPreferencesAsync(_userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<NotificationPreferencesResponse> result = await _controller.GetNotificationPreferences();

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while retrieving notification preferences");
    }

    #endregion

    #region UpdateNotificationPreferences

    [Fact]
    public async Task UpdateNotificationPreferences_WithValidRequest_ReturnsOk()
    {
        UpdateNotificationPreferencesRequest request = new() { EnabledTaskAssignedToMe = true, EnabledTaskAssignedToGroup = true };
        NotificationPreferences prefs = new(true, true);
        _mockUserService.Setup(s => s.UpdateNotificationPreferencesAsync(_userId, It.IsAny<UpdateNotificationPreferencesCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(prefs);

        ActionResult<NotificationPreferencesResponse> result = await _controller.UpdateNotificationPreferences(request);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        NotificationPreferencesResponse returned = okResult.Value.Should().BeOfType<NotificationPreferencesResponse>().Subject;
        returned.EnabledTaskAssignedToGroup.Should().BeTrue();
        _mockUserService.Verify(s => s.UpdateNotificationPreferencesAsync(_userId, It.IsAny<UpdateNotificationPreferencesCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateNotificationPreferences_WithNullRequest_ReturnsBadRequest()
    {
        ActionResult<NotificationPreferencesResponse> result = await _controller.UpdateNotificationPreferences(null!);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task UpdateNotificationPreferences_WhenUserNotFound_ReturnsNotFound()
    {
        UpdateNotificationPreferencesRequest request = new();
        _mockUserService.Setup(s => s.UpdateNotificationPreferencesAsync(_userId, It.IsAny<UpdateNotificationPreferencesCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("User not found"));

        ActionResult<NotificationPreferencesResponse> result = await _controller.UpdateNotificationPreferences(request);

        NotFoundObjectResult notFound = result.Result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFound.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task UpdateNotificationPreferences_WhenExceptionThrown_ReturnsInternalServerError()
    {
        UpdateNotificationPreferencesRequest request = new();
        _mockUserService.Setup(s => s.UpdateNotificationPreferencesAsync(_userId, It.IsAny<UpdateNotificationPreferencesCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<NotificationPreferencesResponse> result = await _controller.UpdateNotificationPreferences(request);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while updating notification preferences");
    }

    #endregion

    #region ChangePassword

    [Fact]
    public async Task ChangePassword_WithValidRequest_ReturnsOk()
    {
        ChangePasswordRequest request = new() { CurrentPassword = "old", NewPassword = "new" };
        _mockUserService.Setup(s => s.ChangePasswordAsync(_userId, It.IsAny<ChangePasswordCommand>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ActionResult result = await _controller.ChangePassword(request);

        result.Should().BeOfType<OkResult>();
        _mockUserService.Verify(s => s.ChangePasswordAsync(_userId, It.IsAny<ChangePasswordCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangePassword_WithNullRequest_ReturnsBadRequest()
    {
        ActionResult result = await _controller.ChangePassword(null!);

        BadRequestObjectResult badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task ChangePassword_WhenArgumentException_ReturnsBadRequest()
    {
        ChangePasswordRequest request = new() { CurrentPassword = "wrong", NewPassword = "new" };
        _mockUserService.Setup(s => s.ChangePasswordAsync(_userId, It.IsAny<ChangePasswordCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Current password is incorrect"));

        ActionResult result = await _controller.ChangePassword(request);

        BadRequestObjectResult badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task ChangePassword_WhenUserNotFound_ReturnsNotFound()
    {
        ChangePasswordRequest request = new() { CurrentPassword = "old", NewPassword = "new" };
        _mockUserService.Setup(s => s.ChangePasswordAsync(_userId, It.IsAny<ChangePasswordCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("User not found"));

        ActionResult result = await _controller.ChangePassword(request);

        NotFoundObjectResult notFound = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFound.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task ChangePassword_WhenExceptionThrown_ReturnsInternalServerError()
    {
        ChangePasswordRequest request = new() { CurrentPassword = "old", NewPassword = "new" };
        _mockUserService.Setup(s => s.ChangePasswordAsync(_userId, It.IsAny<ChangePasswordCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult result = await _controller.ChangePassword(request);

        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while changing password");
    }

    #endregion

    #region GetSessions

    [Fact]
    public async Task GetSessions_WhenFound_ReturnsOkWithSessions()
    {
        List<UserSession> sessions = new()
        {
            new UserSession("tok1", DateTime.UtcNow.AddDays(1), DateTime.UtcNow)
        };
        _mockAuthService.Setup(s => s.GetUserSessionsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        ActionResult<List<UserSession>> result = await _controller.GetSessions();

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        List<UserSession> returned = okResult.Value.Should().BeAssignableTo<List<UserSession>>().Subject;
        returned.Should().HaveCount(1);
        returned[0].SessionToken.Should().Be("tok1");
    }

    [Fact]
    public async Task GetSessions_WhenEmpty_ReturnsOkWithEmptyList()
    {
        _mockAuthService.Setup(s => s.GetUserSessionsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserSession>());

        ActionResult<List<UserSession>> result = await _controller.GetSessions();

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        List<UserSession> returned = okResult.Value.Should().BeAssignableTo<List<UserSession>>().Subject;
        returned.Should().BeEmpty();
    }

    [Fact]
    public async Task GetSessions_WhenExceptionThrown_ReturnsInternalServerError()
    {
        _mockAuthService.Setup(s => s.GetUserSessionsAsync(_userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<List<UserSession>> result = await _controller.GetSessions();

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while retrieving sessions");
    }

    #endregion

    #region DeleteSession

    [Fact]
    public async Task DeleteSession_WithValidToken_ReturnsOk()
    {
        string token = "valid-session-token";
        _mockAuthService.Setup(s => s.DeleteSessionAsync(token, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ActionResult result = await _controller.DeleteSession(token);

        result.Should().BeOfType<OkResult>();
        _mockAuthService.Verify(s => s.DeleteSessionAsync(token, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteSession_WithNullToken_ReturnsBadRequest()
    {
        ActionResult result = await _controller.DeleteSession(null!);

        BadRequestObjectResult badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Session token is required");
    }

    [Fact]
    public async Task DeleteSession_WithEmptyToken_ReturnsBadRequest()
    {
        ActionResult result = await _controller.DeleteSession(string.Empty);

        BadRequestObjectResult badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Session token is required");
    }

    [Fact]
    public async Task DeleteSession_WithWhitespaceToken_ReturnsBadRequest()
    {
        ActionResult result = await _controller.DeleteSession("   ");

        BadRequestObjectResult badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Session token is required");
    }

    [Fact]
    public async Task DeleteSession_WhenExceptionThrown_ReturnsInternalServerError()
    {
        string token = "token";
        _mockAuthService.Setup(s => s.DeleteSessionAsync(token, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult result = await _controller.DeleteSession(token);

        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while deleting session");
    }

    #endregion

    #region CheckEmailAvailable

    [Fact]
    public async Task CheckEmailAvailable_WhenAvailable_ReturnsOkWithTrue()
    {
        string email = "new@example.com";
        _mockUserService.Setup(s => s.IsEmailAvailableAsync(email, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        ActionResult<CheckEmailAvailableResponse> result = await _controller.CheckEmailAvailable(email);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        CheckEmailAvailableResponse returned = okResult.Value.Should().BeOfType<CheckEmailAvailableResponse>().Subject;
        returned.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public async Task CheckEmailAvailable_WhenNotAvailable_ReturnsOkWithFalse()
    {
        string email = "taken@example.com";
        _mockUserService.Setup(s => s.IsEmailAvailableAsync(email, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        ActionResult<CheckEmailAvailableResponse> result = await _controller.CheckEmailAvailable(email);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        CheckEmailAvailableResponse returned = okResult.Value.Should().BeOfType<CheckEmailAvailableResponse>().Subject;
        returned.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task CheckEmailAvailable_WithNullEmail_ReturnsBadRequest()
    {
        ActionResult<CheckEmailAvailableResponse> result = await _controller.CheckEmailAvailable(null!);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Email is required");
    }

    [Fact]
    public async Task CheckEmailAvailable_WithEmptyEmail_ReturnsBadRequest()
    {
        ActionResult<CheckEmailAvailableResponse> result = await _controller.CheckEmailAvailable(string.Empty);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Email is required");
    }

    [Fact]
    public async Task CheckEmailAvailable_WithWhitespaceEmail_ReturnsBadRequest()
    {
        ActionResult<CheckEmailAvailableResponse> result = await _controller.CheckEmailAvailable("   ");

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Email is required");
    }

    [Fact]
    public async Task CheckEmailAvailable_WhenExceptionThrown_ReturnsInternalServerError()
    {
        string email = "test@example.com";
        _mockUserService.Setup(s => s.IsEmailAvailableAsync(email, _userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<CheckEmailAvailableResponse> result = await _controller.CheckEmailAvailable(email);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while checking email availability");
    }

    #endregion

    #region CompleteOnboarding

    [Fact]
    public async Task CompleteOnboarding_WithValidRequest_ReturnsOkWithRedirect()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.UserId).Returns(userId);

        CompleteOnboardingRequest request = new()
        {
            ActiveSteps = new List<string> { "profile" },
            ProfileStep = new ProfileStepRequest
            {
                Action = "update",
                Name = "Test User",
                Phone = "1234567890"
            }
        };

        _mockUserService.Setup(s => s.CompleteOnboardingAsync(userId, It.IsAny<CompleteOnboardingCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("/dashboard/organizations");

        // Act
        ActionResult<CompleteOnboardingResponse> result = await _controller.CompleteOnboarding(request);

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        CompleteOnboardingResponse returnedResponse = okResult.Value.Should().BeAssignableTo<CompleteOnboardingResponse>().Subject;
        returnedResponse.Redirect.Should().Be("/dashboard/organizations");
        _mockUserService.Verify(s => s.CompleteOnboardingAsync(userId, It.IsAny<CompleteOnboardingCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CompleteOnboarding_WithNullRequest_ReturnsBadRequest()
    {
        // Act
        ActionResult<CompleteOnboardingResponse> result = await _controller.CompleteOnboarding(null!);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task CompleteOnboarding_WithInvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.UserId).Returns(userId);

        CompleteOnboardingRequest request = new()
        {
            ActiveSteps = new List<string> { "organization" },
            OrganizationStep = new OrganizationStepRequest
            {
                Name = "Test Org",
                Slug = "existing-slug"
            }
        };

        _mockUserService.Setup(s => s.CompleteOnboardingAsync(userId, It.IsAny<CompleteOnboardingCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Slug is already taken"));

        // Act
        ActionResult<CompleteOnboardingResponse> result = await _controller.CompleteOnboarding(request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task CompleteOnboarding_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.UserId).Returns(userId);

        CompleteOnboardingRequest request = new()
        {
            ActiveSteps = new List<string> { "profile" }
        };

        _mockUserService.Setup(s => s.CompleteOnboardingAsync(userId, It.IsAny<CompleteOnboardingCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult<CompleteOnboardingResponse> result = await _controller.CompleteOnboarding(request);

        // Assert
        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while completing onboarding");
    }

    #endregion

    #region DeleteAccount

    [Fact]
    public async Task DeleteAccount_WithValidRequest_ReturnsOk()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.UserId).Returns(userId);

        _mockUserService.Setup(s => s.DeleteAccountAsync(userId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.DeleteAccount();

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockUserService.Verify(s => s.DeleteAccountAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAccount_WhenUserOwnsOrganization_ReturnsBadRequest()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.UserId).Returns(userId);

        _mockUserService.Setup(s => s.DeleteAccountAsync(userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Cannot delete account: user owns an organization"));

        // Act
        ActionResult result = await _controller.DeleteAccount();

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task DeleteAccount_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.UserId).Returns(userId);

        _mockUserService.Setup(s => s.DeleteAccountAsync(userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.DeleteAccount();

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while deleting the account");
    }

    #endregion

    #region GetUsers (List Users)

    // NOTE: The GET /api/users endpoint does not exist in UsersController yet.
    // These tests document the expected behavior once the endpoint is implemented.
    // The tests will not compile until the endpoint is added to the controller.

    /*
    [Fact]
    public async Task GetUsers_ReturnsOkWithUsers()
    {
        // Arrange
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        List<UserDto> users = new()
        {
            new() { Id = Guid.NewGuid(), Name = "User 1", ImageUrl = null },
            new() { Id = Guid.NewGuid(), Name = "User 2", ImageUrl = null }
        };

        _mockUserService.Setup(s => s.GetUsersAsync(organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);

        // Act
        ActionResult<List<UserDto>> result = await _controller.GetUsers();

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        List<UserDto> returnedUsers = okResult.Value.Should().BeAssignableTo<List<UserDto>>().Subject;
        returnedUsers.Should().HaveCount(2);
        returnedUsers[0].Name.Should().Be("User 1");
        _mockUserService.Verify(s => s.GetUsersAsync(organizationId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetUsers_WhenNoUsers_ReturnsEmptyList()
    {
        // Arrange
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        _mockUserService.Setup(s => s.GetUsersAsync(organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserDto>());

        // Act
        ActionResult<List<UserDto>> result = await _controller.GetUsers();

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        List<UserDto> returnedUsers = okResult.Value.Should().BeAssignableTo<List<UserDto>>().Subject;
        returnedUsers.Should().BeEmpty();
    }

    [Fact]
    public async Task GetUsers_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        _mockUserService.Setup(s => s.GetUsersAsync(organizationId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult<List<UserDto>> result = await _controller.GetUsers();

        // Assert
        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while retrieving users");
    }
    */

    #endregion

    #region GetUser (Get User by ID)

    // NOTE: The GET /api/users/{id} endpoint does not exist in UsersController yet.
    // These tests document the expected behavior once the endpoint is implemented.
    // The tests will not compile until the endpoint is added to the controller.

    /*
    [Fact]
    public async Task GetUser_WithEmptyId_ReturnsBadRequest()
    {
        // Act
        ActionResult<UserDto> result = await _controller.GetUser(Guid.Empty);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task GetUser_WhenNotFound_ReturnsNotFound()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        _mockUserService.Setup(s => s.GetUserByIdAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserDto?)null);

        // Act
        ActionResult<UserDto> result = await _controller.GetUser(userId);

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetUser_WhenFound_ReturnsOkWithUser()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        UserDto user = new()
        {
            Id = userId,
            Name = "Test User",
            ImageUrl = "https://example.com/image.jpg"
        };

        _mockUserService.Setup(s => s.GetUserByIdAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        ActionResult<UserDto> result = await _controller.GetUser(userId);

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        UserDto returnedUser = okResult.Value.Should().BeOfType<UserDto>().Subject;
        returnedUser.Id.Should().Be(userId);
        returnedUser.Name.Should().Be("Test User");
        _mockUserService.Verify(s => s.GetUserByIdAsync(userId, organizationId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetUser_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        _mockUserService.Setup(s => s.GetUserByIdAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult<UserDto> result = await _controller.GetUser(userId);

        // Assert
        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while retrieving the user");
    }
    */

    #endregion

    #region UpdateUser (Update User by ID)

    // NOTE: The PUT /api/users/{id} endpoint does not exist in UsersController yet.
    // These tests document the expected behavior once the endpoint is implemented.
    // The tests will not compile until the endpoint is added to the controller.

    /*
    [Fact]
    public async Task UpdateUser_WithEmptyId_ReturnsBadRequest()
    {
        // Arrange
        UpdateUserRequest request = new()
        {
            Name = "Updated Name"
        };

        // Act
        ActionResult<UserDto> result = await _controller.UpdateUser(Guid.Empty, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task UpdateUser_WithNullRequest_ReturnsBadRequest()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        ActionResult<UserDto> result = await _controller.UpdateUser(userId, null!);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task UpdateUser_WithValidRequest_ReturnsOkWithUpdatedUser()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        UpdateUserRequest request = new()
        {
            Name = "Updated Name",
            ImageUrl = "https://example.com/new-image.jpg"
        };

        UserDto updatedUser = new()
        {
            Id = userId,
            Name = "Updated Name",
            ImageUrl = "https://example.com/new-image.jpg"
        };

        _mockUserService.Setup(s => s.UpdateUserAsync(userId, organizationId, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedUser);

        // Act
        ActionResult<UserDto> result = await _controller.UpdateUser(userId, request);

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        UserDto returnedUser = okResult.Value.Should().BeOfType<UserDto>().Subject;
        returnedUser.Id.Should().Be(userId);
        returnedUser.Name.Should().Be("Updated Name");
        _mockUserService.Verify(s => s.UpdateUserAsync(userId, organizationId, request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateUser_WhenUserNotFound_ReturnsNotFound()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        UpdateUserRequest request = new()
        {
            Name = "Updated Name"
        };

        _mockUserService.Setup(s => s.UpdateUserAsync(userId, organizationId, request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("User not found"));

        // Act
        ActionResult<UserDto> result = await _controller.UpdateUser(userId, request);

        // Assert
        NotFoundResult notFoundResult = result.Result.Should().BeOfType<NotFoundResult>().Subject;
    }

    [Fact]
    public async Task UpdateUser_WhenInvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        UpdateUserRequest request = new()
        {
            Name = "Updated Name"
        };

        _mockUserService.Setup(s => s.UpdateUserAsync(userId, organizationId, request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invalid operation"));

        // Act
        ActionResult<UserDto> result = await _controller.UpdateUser(userId, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Invalid operation");
    }

    [Fact]
    public async Task UpdateUser_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.OrganizationId).Returns(organizationId);

        UpdateUserRequest request = new()
        {
            Name = "Updated Name"
        };

        _mockUserService.Setup(s => s.UpdateUserAsync(userId, organizationId, request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult<UserDto> result = await _controller.UpdateUser(userId, request);

        // Assert
        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while updating the user");
    }
    */

    #endregion

    #region Authorization Errors

    // NOTE: Authorization is handled by AuthorizationMiddleware, not directly in the controller.
    // These tests document how authorization errors should be handled if tested at the controller level.
    // In practice, authorization should be tested via integration tests or middleware tests.

    /*
    [Fact]
    public async Task GetUsers_WhenUserNotAuthorized_ReturnsForbidden()
    {
        // This would typically be handled by AuthorizationMiddleware with [RequireAdmin] attribute
        // Controller-level tests would need to mock the authorization context
        // For now, this is documented as a scenario that should be covered in integration tests
    }

    [Fact]
    public async Task GetUser_WhenUserNotAuthorized_ReturnsForbidden()
    {
        // This would typically be handled by AuthorizationMiddleware
        // Controller-level tests would need to mock the authorization context
        // For now, this is documented as a scenario that should be covered in integration tests
    }

    [Fact]
    public async Task UpdateUser_WhenUserNotAuthorized_ReturnsForbidden()
    {
        // This would typically be handled by AuthorizationMiddleware with [RequireAdmin] attribute
        // Controller-level tests would need to mock the authorization context
        // For now, this is documented as a scenario that should be covered in integration tests
    }
    */

    #endregion
}
