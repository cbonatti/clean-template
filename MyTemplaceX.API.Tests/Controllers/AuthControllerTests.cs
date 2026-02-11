using FluentAssertions;
using MyTemplaceX.API.Controllers;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Auth.Commands.Login;
using MyTemplaceX.Application.Auth.Commands.Register;
using MyTemplaceX.Application.Auth.Queries.GetSession;
using MyTemplaceX.Application.Auth.Queries.Login;
using MyTemplaceX.Application.Auth.Queries.Register;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Contracts.Requests.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.API.Tests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IAuthenticationService> _mockAuthService;
    private readonly Mock<IUserContext> _mockUserContext;
    private readonly Mock<IBlobStorageService> _mockBlobStorageService;
    private readonly Mock<ILogger<AuthController>> _mockLogger;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _mockAuthService = new Mock<IAuthenticationService>();
        _mockUserContext = new Mock<IUserContext>();
        _mockBlobStorageService = new Mock<IBlobStorageService>();
        _mockLogger = new Mock<ILogger<AuthController>>();

        _controller = new AuthController(
            _mockAuthService.Object,
            _mockUserContext.Object,
            _mockBlobStorageService.Object,
            _mockLogger.Object);
    }

    #region Register

    [Fact]
    public async Task Register_WithValidRequest_ReturnsOk()
    {
        // Arrange
        RegisterCommand command = new("Test User", "test@example.com", "Password123!");
        RegisterResult registerResult = new(Guid.NewGuid(), "test@example.com");

        _mockAuthService.Setup(s => s.RegisterAsync(command, It.IsAny<CancellationToken>()))
            .ReturnsAsync(registerResult);

        // Act
        ActionResult<RegisterResult> result = await _controller.Register(command);

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        RegisterResult returnedResponse = okResult.Value.Should().BeAssignableTo<RegisterResult>().Subject;
        returnedResponse.Email.Should().Be("test@example.com");
        _mockAuthService.Verify(s => s.RegisterAsync(command, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_WithInvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        RegisterCommand command = new("Test User", "existing@example.com", "Password123!");

        _mockAuthService.Setup(s => s.RegisterAsync(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Email already exists"));

        // Act
        ActionResult<RegisterResult> result = await _controller.Register(command);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task Register_WithArgumentException_ReturnsBadRequest()
    {
        // Arrange
        RegisterCommand command = new("Test User", "invalid-email", "Password123!");

        _mockAuthService.Setup(s => s.RegisterAsync(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Invalid email format"));

        // Act
        ActionResult<RegisterResult> result = await _controller.Register(command);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task Register_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        RegisterCommand command = new("Test User", "test@example.com", "Password123!");

        _mockAuthService.Setup(s => s.RegisterAsync(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult<RegisterResult> result = await _controller.Register(command);

        // Assert
        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred during registration");
    }

    #endregion

    #region Login

    [Fact]
    public async Task Login_WithValidRequest_ReturnsOk()
    {
        // Arrange
        LoginCommand command = new("test@example.com", "Password123!");
        Guid userId = Guid.NewGuid();
        AuthUser authUser = new(userId, "test@example.com", "Test User", null);
        LoginResult loginResult = new(
            "session-token-123",
            DateTime.UtcNow.AddDays(30),
            authUser,
            null,
            null,
            null,
            false,
            false);

        _mockAuthService.Setup(s => s.LoginAsync(command, It.IsAny<CancellationToken>()))
            .ReturnsAsync(loginResult);

        // Act
        ActionResult<LoginResult> result = await _controller.Login(command);

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        LoginResult returnedResponse = okResult.Value.Should().BeAssignableTo<LoginResult>().Subject;
        returnedResponse.SessionToken.Should().Be("session-token-123");
        _mockAuthService.Verify(s => s.LoginAsync(command, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_WithUnauthorizedAccessException_ReturnsUnauthorized()
    {
        // Arrange
        LoginCommand command = new("test@example.com", "WrongPassword");

        _mockAuthService.Setup(s => s.LoginAsync(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Invalid credentials"));

        // Act
        ActionResult<LoginResult> result = await _controller.Login(command);

        // Assert
        UnauthorizedObjectResult unauthorizedResult = result.Result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        unauthorizedResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task Login_WithNonExistentUser_ReturnsUnauthorized()
    {
        // Arrange
        LoginCommand command = new("nonexistent@example.com", "Password123!");

        _mockAuthService.Setup(s => s.LoginAsync(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("User not found"));

        // Act
        ActionResult<LoginResult> result = await _controller.Login(command);

        // Assert
        UnauthorizedObjectResult unauthorizedResult = result.Result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        unauthorizedResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task Login_WithEmptyPassword_ReturnsUnauthorized()
    {
        // Arrange
        LoginCommand command = new("test@example.com", string.Empty);

        _mockAuthService.Setup(s => s.LoginAsync(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Password is required"));

        // Act
        ActionResult<LoginResult> result = await _controller.Login(command);

        // Assert
        UnauthorizedObjectResult unauthorizedResult = result.Result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        unauthorizedResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task Login_WithEmptyEmail_ReturnsUnauthorized()
    {
        // Arrange
        LoginCommand command = new(string.Empty, "Password123!");

        _mockAuthService.Setup(s => s.LoginAsync(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Email is required"));

        // Act
        ActionResult<LoginResult> result = await _controller.Login(command);

        // Assert
        UnauthorizedObjectResult unauthorizedResult = result.Result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        unauthorizedResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task Login_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        LoginCommand command = new("test@example.com", "Password123!");

        _mockAuthService.Setup(s => s.LoginAsync(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult<LoginResult> result = await _controller.Login(command);

        // Assert
        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred during login");
    }

    #endregion

    #region Logout

    [Fact]
    public async Task Logout_WithValidToken_ReturnsOk()
    {
        // Arrange
        string authorization = "Bearer session-token-123";

        _mockAuthService.Setup(s => s.LogoutAsync("session-token-123", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.Logout(authorization);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.LogoutAsync("session-token-123", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Logout_WithNullAuthorization_ReturnsBadRequest()
    {
        // Act
        ActionResult result = await _controller.Logout(null);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task Logout_WithEmptyAuthorization_ReturnsBadRequest()
    {
        // Act
        ActionResult result = await _controller.Logout(string.Empty);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task Logout_WithWhitespaceAuthorization_ReturnsBadRequest()
    {
        // Act
        ActionResult result = await _controller.Logout("   ");

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task Logout_WithTokenWithoutBearerPrefix_ReturnsOk()
    {
        // Arrange
        string authorization = "session-token-123";

        _mockAuthService.Setup(s => s.LogoutAsync("session-token-123", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.Logout(authorization);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.LogoutAsync("session-token-123", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Logout_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        string authorization = "Bearer session-token-123";

        _mockAuthService.Setup(s => s.LogoutAsync("session-token-123", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.Logout(authorization);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred during logout");
    }

    #endregion

    #region VerifyEmailWithToken

    [Fact]
    public async Task VerifyEmailWithToken_WithValidToken_ReturnsOk()
    {
        // Arrange
        VerifyEmailTokenRequest request = new()
        {
            Token = "verification-token-123"
        };

        _mockAuthService.Setup(s => s.VerifyEmailWithTokenAsync("verification-token-123", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.VerifyEmailWithToken(request);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.VerifyEmailWithTokenAsync("verification-token-123", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyEmailWithToken_WithNotFoundException_ReturnsNotFound()
    {
        // Arrange
        VerifyEmailTokenRequest request = new()
        {
            Token = "invalid-token"
        };

        _mockAuthService.Setup(s => s.VerifyEmailWithTokenAsync("invalid-token", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Token not found"));

        // Act
        ActionResult result = await _controller.VerifyEmailWithToken(request);

        // Assert
        NotFoundObjectResult notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task VerifyEmailWithToken_WithInvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        VerifyEmailTokenRequest request = new()
        {
            Token = "expired-token"
        };

        _mockAuthService.Setup(s => s.VerifyEmailWithTokenAsync("expired-token", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Token expired"));

        // Act
        ActionResult result = await _controller.VerifyEmailWithToken(request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task VerifyEmailWithToken_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        VerifyEmailTokenRequest request = new() { Token = "token" };
        _mockAuthService.Setup(s => s.VerifyEmailWithTokenAsync("token", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.VerifyEmailWithToken(request);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred during email verification");
    }

    #endregion

    #region VerifyEmailWithOtp

    [Fact]
    public async Task VerifyEmailWithOtp_WithValidOtp_ReturnsOk()
    {
        // Arrange
        VerifyEmailOtpRequest request = new() { Otp = "123456" };
        _mockAuthService.Setup(s => s.VerifyEmailWithOtpAsync("123456", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.VerifyEmailWithOtp(request);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.VerifyEmailWithOtpAsync("123456", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyEmailWithOtp_WithNotFoundException_ReturnsNotFound()
    {
        // Arrange
        VerifyEmailOtpRequest request = new() { Otp = "000000" };
        _mockAuthService.Setup(s => s.VerifyEmailWithOtpAsync("000000", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Invalid verification OTP"));

        // Act
        ActionResult result = await _controller.VerifyEmailWithOtp(request);

        // Assert
        NotFoundObjectResult notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task VerifyEmailWithOtp_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        VerifyEmailOtpRequest request = new() { Otp = "123456" };
        _mockAuthService.Setup(s => s.VerifyEmailWithOtpAsync("123456", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.VerifyEmailWithOtp(request);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred during email verification");
    }

    #endregion

    #region ResendVerification

    [Fact]
    public async Task ResendVerification_WithValidEmail_ReturnsOk()
    {
        // Arrange
        ResendVerificationRequest request = new() { Email = "user@example.com" };
        _mockAuthService.Setup(s => s.ResendVerificationEmailAsync("user@example.com", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.ResendVerification(request);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.ResendVerificationEmailAsync("user@example.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResendVerification_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        ResendVerificationRequest request = new() { Email = "user@example.com" };
        _mockAuthService.Setup(s => s.ResendVerificationEmailAsync("user@example.com", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("SMTP error"));

        // Act
        ActionResult result = await _controller.ResendVerification(request);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while resending verification email");
    }

    #endregion

    #region ForgotPassword

    [Fact]
    public async Task ForgotPassword_WithValidEmail_ReturnsOk()
    {
        // Arrange
        ForgotPasswordRequest request = new() { Email = "user@example.com" };
        _mockAuthService.Setup(s => s.SendPasswordResetInstructionsAsync("user@example.com", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.ForgotPassword(request);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.SendPasswordResetInstructionsAsync("user@example.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ForgotPassword_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        ForgotPasswordRequest request = new() { Email = "user@example.com" };
        _mockAuthService.Setup(s => s.SendPasswordResetInstructionsAsync("user@example.com", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Email service error"));

        // Act
        ActionResult result = await _controller.ForgotPassword(request);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while sending password reset instructions");
    }

    #endregion

    #region ResetPassword

    [Fact]
    public async Task ResetPassword_WithValidRequest_ReturnsOk()
    {
        // Arrange
        MyTemplaceX.Contracts.Requests.Auth.ResetPasswordRequest request = new()
        {
            RequestId = Guid.NewGuid(),
            NewPassword = "NewPassword123!"
        };

        _mockAuthService.Setup(s => s.ResetPasswordAsync(request.RequestId, request.NewPassword, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.ResetPassword(request);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.ResetPasswordAsync(request.RequestId, request.NewPassword, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResetPassword_WithNotFoundException_ReturnsNotFound()
    {
        // Arrange
        MyTemplaceX.Contracts.Requests.Auth.ResetPasswordRequest request = new()
        {
            RequestId = Guid.NewGuid(),
            NewPassword = "NewPassword123!"
        };

        _mockAuthService.Setup(s => s.ResetPasswordAsync(request.RequestId, request.NewPassword, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Request not found"));

        // Act
        ActionResult result = await _controller.ResetPassword(request);

        // Assert
        NotFoundObjectResult notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task ResetPassword_WithInvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        MyTemplaceX.Contracts.Requests.Auth.ResetPasswordRequest request = new()
        {
            RequestId = Guid.NewGuid(),
            NewPassword = "NewPassword123!"
        };

        _mockAuthService.Setup(s => s.ResetPasswordAsync(request.RequestId, request.NewPassword, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Request expired"));

        // Act
        ActionResult result = await _controller.ResetPassword(request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task ResetPassword_WithArgumentException_ReturnsBadRequest()
    {
        // Arrange
        MyTemplaceX.Contracts.Requests.Auth.ResetPasswordRequest request = new()
        {
            RequestId = Guid.NewGuid(),
            NewPassword = "short"
        };
        _mockAuthService.Setup(s => s.ResetPasswordAsync(request.RequestId, request.NewPassword, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Password does not meet requirements"));

        // Act
        ActionResult result = await _controller.ResetPassword(request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task ResetPassword_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        MyTemplaceX.Contracts.Requests.Auth.ResetPasswordRequest request = new()
        {
            RequestId = Guid.NewGuid(),
            NewPassword = "NewPassword123!"
        };
        _mockAuthService.Setup(s => s.ResetPasswordAsync(request.RequestId, request.NewPassword, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.ResetPassword(request);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while resetting password");
    }

    #endregion

    #region RequestEmailChange

    [Fact]
    public async Task RequestEmailChange_WithValidRequest_ReturnsOk()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.UserId).Returns(userId);

        RequestEmailChangeRequest request = new()
        {
            NewEmail = "newemail@example.com"
        };

        _mockAuthService.Setup(s => s.RequestEmailChangeAsync(userId, request.NewEmail, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.RequestEmailChange(request);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.RequestEmailChangeAsync(userId, request.NewEmail, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RequestEmailChange_WithNullRequest_ReturnsBadRequest()
    {
        // Act
        ActionResult result = await _controller.RequestEmailChange(null!);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("New email is required");
    }

    [Fact]
    public async Task RequestEmailChange_WithEmptyEmail_ReturnsBadRequest()
    {
        // Arrange
        RequestEmailChangeRequest request = new()
        {
            NewEmail = string.Empty
        };

        // Act
        ActionResult result = await _controller.RequestEmailChange(request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("New email is required");
    }

    [Fact]
    public async Task RequestEmailChange_WithWhitespaceEmail_ReturnsBadRequest()
    {
        // Arrange
        RequestEmailChangeRequest request = new() { NewEmail = "   " };

        // Act
        ActionResult result = await _controller.RequestEmailChange(request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("New email is required");
    }

    [Fact]
    public async Task RequestEmailChange_WithInvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.UserId).Returns(userId);
        RequestEmailChangeRequest request = new() { NewEmail = "taken@example.com" };
        _mockAuthService.Setup(s => s.RequestEmailChangeAsync(userId, request.NewEmail, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Email already in use"));

        // Act
        ActionResult result = await _controller.RequestEmailChange(request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task RequestEmailChange_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockUserContext.Setup(c => c.UserId).Returns(userId);
        RequestEmailChangeRequest request = new() { NewEmail = "new@example.com" };
        _mockAuthService.Setup(s => s.RequestEmailChangeAsync(userId, request.NewEmail, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.RequestEmailChange(request);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while requesting email change");
    }

    #endregion

    #region ChangeEmail

    [Fact]
    public async Task ChangeEmail_WithValidRequest_ReturnsOk()
    {
        // Arrange
        MyTemplaceX.Contracts.Requests.Auth.ChangeEmailRequest request = new()
        {
            RequestId = Guid.NewGuid()
        };

        _mockAuthService.Setup(s => s.ChangeEmailAsync(request.RequestId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.ChangeEmail(request);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.ChangeEmailAsync(request.RequestId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangeEmail_WithNotFoundException_ReturnsNotFound()
    {
        // Arrange
        MyTemplaceX.Contracts.Requests.Auth.ChangeEmailRequest request = new()
        {
            RequestId = Guid.NewGuid()
        };

        _mockAuthService.Setup(s => s.ChangeEmailAsync(request.RequestId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Request not found"));

        // Act
        ActionResult result = await _controller.ChangeEmail(request);

        // Assert
        NotFoundObjectResult notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task ChangeEmail_WithInvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        MyTemplaceX.Contracts.Requests.Auth.ChangeEmailRequest request = new() { RequestId = Guid.NewGuid() };
        _mockAuthService.Setup(s => s.ChangeEmailAsync(request.RequestId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Request expired"));

        // Act
        ActionResult result = await _controller.ChangeEmail(request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("error"));
    }

    [Fact]
    public async Task ChangeEmail_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        MyTemplaceX.Contracts.Requests.Auth.ChangeEmailRequest request = new() { RequestId = Guid.NewGuid() };
        _mockAuthService.Setup(s => s.ChangeEmailAsync(request.RequestId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.ChangeEmail(request);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while changing email");
    }

    #endregion

    #region GetSessions

    [Fact]
    public async Task GetSessions_ReturnsBadRequest_RequiresAuthentication()
    {
        // Act - endpoint currently always returns BadRequest (TODO: auth middleware)
        ActionResult<List<UserSession>> result = await _controller.GetSessions();

        // Assert
        BadRequestObjectResult badRequestResult = result.Result!.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeAssignableTo<object>().Subject
            .Should().Match<object>(v => v.ToString()!.Contains("authentication"));
    }

    #endregion

    #region DeleteSession

    [Fact]
    public async Task DeleteSession_WithValidToken_ReturnsOk()
    {
        // Arrange
        string sessionToken = "session-token-abc";
        _mockAuthService.Setup(s => s.DeleteSessionAsync(sessionToken, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.DeleteSession(sessionToken);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockAuthService.Verify(s => s.DeleteSessionAsync(sessionToken, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteSession_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        string sessionToken = "session-token-abc";
        _mockAuthService.Setup(s => s.DeleteSessionAsync(sessionToken, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.DeleteSession(sessionToken);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while deleting session");
    }

    #endregion
}
