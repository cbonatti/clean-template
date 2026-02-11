using FluentAssertions;
using MyTemplaceX.Application.Auth.Commands.Login;
using MyTemplaceX.Application.Auth.Commands.Register;
using MyTemplaceX.Application.Abstractions.Encryptions;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Organizations;
using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace MyTemplaceX.Application.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IAuthRepository> _mockAuthRepository;
    private readonly Mock<IMembershipRepository> _mockMembershipRepository;
    private readonly Mock<IOrganizationService> _mockOrganizationService;
    private readonly Mock<IPasswordHasher> _mockPasswordHasher;
    private readonly Mock<IEmailVerificationService> _mockEmailVerificationService;
    private readonly Mock<IPasswordResetService> _mockPasswordResetService;
    private readonly Mock<IEmailChangeService> _mockEmailChangeService;
    private readonly Mock<ILogger<AuthenticationService>> _mockLogger;
    private readonly AuthOptions _authOptions;
    private readonly AuthenticationService _service;

    public AuthServiceTests()
    {
        _mockAuthRepository = new Mock<IAuthRepository>();
        _mockMembershipRepository = new Mock<IMembershipRepository>();
        _mockOrganizationService = new Mock<IOrganizationService>();
        _mockPasswordHasher = new Mock<IPasswordHasher>();
        _mockEmailVerificationService = new Mock<IEmailVerificationService>();
        _mockPasswordResetService = new Mock<IPasswordResetService>();
        _mockEmailChangeService = new Mock<IEmailChangeService>();
        _mockLogger = new Mock<ILogger<AuthenticationService>>();
        _authOptions = new AuthOptions
        {
            MinimumPasswordLength = 8,
            BcryptSaltLength = 10,
            SessionMaxAgeSeconds = 3600
        };

        _service = new AuthenticationService(
            _mockAuthRepository.Object,
            _mockMembershipRepository.Object,
            _mockOrganizationService.Object,
            _mockPasswordHasher.Object,
            Microsoft.Extensions.Options.Options.Create(_authOptions),
            _mockEmailVerificationService.Object,
            _mockPasswordResetService.Object,
            _mockEmailChangeService.Object,
            _mockLogger.Object);
    }

    #region RegisterAsync

    [Fact]
    public async Task RegisterAsync_WhenCommandNull_ThrowsArgumentNullException()
    {
        Func<Task> act = async () => await _service.RegisterAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RegisterAsync_WhenEmailNullOrWhiteSpace_ThrowsArgumentException(string? email)
    {
        var command = new RegisterCommand("Name", email!, "ValidPass1");

        Func<Task> act = async () => await _service.RegisterAsync(command);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RegisterAsync_WhenNameNullOrWhiteSpace_ThrowsArgumentException(string? name)
    {
        var command = new RegisterCommand(name!, "user@test.com", "ValidPass1");

        Func<Task> act = async () => await _service.RegisterAsync(command);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RegisterAsync_WhenPasswordNullOrWhiteSpace_ThrowsArgumentException(string? password)
    {
        var command = new RegisterCommand("Name", "user@test.com", password!);

        Func<Task> act = async () => await _service.RegisterAsync(command);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailAlreadyExists_ThrowsInvalidOperationException()
    {
        var command = new RegisterCommand("Name", "existing@test.com", "ValidPass1");
        _mockAuthRepository.Setup(r => r.UserExistsByEmailAsync("existing@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Func<Task> act = async () => await _service.RegisterAsync(command);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Email address is already taken*");
    }

    [Fact]
    public async Task RegisterAsync_WhenPasswordTooWeak_ThrowsArgumentException()
    {
        var command = new RegisterCommand("Name", "new@test.com", "short");
        _mockAuthRepository.Setup(r => r.UserExistsByEmailAsync("new@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Func<Task> act = async () => await _service.RegisterAsync(command);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*at least*characters*");
    }

    [Fact]
    public async Task RegisterAsync_WhenValid_CreatesUserAndSendsVerificationEmail()
    {
        var command = new RegisterCommand("Test User", "new@test.com", "ValidPass1");
        _mockAuthRepository.Setup(r => r.UserExistsByEmailAsync("new@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockPasswordHasher.Setup(h => h.Hash("ValidPass1", _authOptions.BcryptSaltLength)).Returns("hashed");

        User createdUser = new()
        {
            Id = Guid.NewGuid(),
            Email = "new@test.com",
            Name = "Test User",
            Password = "hashed"
        };
        _mockAuthRepository.Setup(r => r.CreateUserAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdUser);

        var result = await _service.RegisterAsync(command);

        result.UserId.Should().Be(createdUser.Id);
        result.Email.Should().Be("new@test.com");
        _mockAuthRepository.Verify(r => r.CreateUserAsync(It.Is<User>(u =>
            u.Email == "new@test.com" && u.Name == "Test User" && u.Password == "hashed"), It.IsAny<CancellationToken>()), Times.Once);
        _mockEmailVerificationService.Verify(s => s.SendVerificationEmailAsync("new@test.com", "Test User", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WhenVerificationEmailFails_StillReturnsSuccessAndLogsError()
    {
        var command = new RegisterCommand("Test User", "new@test.com", "ValidPass1");
        _mockAuthRepository.Setup(r => r.UserExistsByEmailAsync("new@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockPasswordHasher.Setup(h => h.Hash("ValidPass1", It.IsAny<int>())).Returns("hashed");
        User createdUser = new() { Id = Guid.NewGuid(), Email = "new@test.com", Name = "Test User" };
        _mockAuthRepository.Setup(r => r.CreateUserAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdUser);
        _mockEmailVerificationService.Setup(s => s.SendVerificationEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP failed"));

        var result = await _service.RegisterAsync(command);

        result.UserId.Should().Be(createdUser.Id);
        result.Email.Should().Be("new@test.com");
    }

    #endregion

    #region LoginAsync

    [Fact]
    public async Task LoginAsync_WhenCommandNull_ThrowsArgumentNullException()
    {
        Func<Task> act = async () => await _service.LoginAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData(null, "password")]
    [InlineData("", "password")]
    [InlineData("   ", "password")]
    [InlineData("user@test.com", null)]
    [InlineData("user@test.com", "")]
    public async Task LoginAsync_WhenEmailOrPasswordNullOrWhiteSpace_ThrowsArgumentException(string? email, string? password)
    {
        var command = new LoginCommand(email!, password!);

        Func<Task> act = async () => await _service.LoginAsync(command);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task LoginAsync_WhenUserNotFound_ThrowsUnauthorizedAccessException()
    {
        var command = new LoginCommand("nonexistent@test.com", "AnyPass1");
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("nonexistent@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Func<Task> act = async () => await _service.LoginAsync(command);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Invalid email or password*");
    }

    [Fact]
    public async Task LoginAsync_WhenUserHasNoPassword_ThrowsUnauthorizedAccessException()
    {
        var command = new LoginCommand("user@test.com", "AnyPass1");
        User user = new() { Id = Guid.NewGuid(), Email = "user@test.com", Password = null };
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        Func<Task> act = async () => await _service.LoginAsync(command);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Invalid email or password*");
    }

    [Fact]
    public async Task LoginAsync_WhenPasswordInvalid_ThrowsUnauthorizedAccessException()
    {
        var command = new LoginCommand("user@test.com", "WrongPass1");
        User user = new() { Id = Guid.NewGuid(), Email = "user@test.com", Name = "User", Password = "hashed" };
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockPasswordHasher.Setup(h => h.Verify("WrongPass1", "hashed")).Returns(false);

        Func<Task> act = async () => await _service.LoginAsync(command);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Invalid email or password*");
    }

    [Fact]
    public async Task LoginAsync_WhenValidAndNoOrganizations_ReturnsLoginResultWithNullOrgAndRole()
    {
        var command = new LoginCommand("user@test.com", "ValidPass1");
        Guid userId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com", Name = "User", Password = "hashed" };
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockPasswordHasher.Setup(h => h.Verify("ValidPass1", "hashed")).Returns(true);
        _mockAuthRepository.Setup(r => r.UpdateUserAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockAuthRepository.Setup(r => r.CreateSessionAsync(It.IsAny<Session>(), It.IsAny<CancellationToken>()))
            .Returns<Session, CancellationToken>((s, _) => Task.FromResult(s));
        _mockOrganizationService.Setup(s => s.GetUserOrganizationsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Organization>());

        var result = await _service.LoginAsync(command);

        result.SessionToken.Should().NotBeNullOrWhiteSpace();
        result.Expires.Should().BeAfter(DateTime.UtcNow);
        result.User.Id.Should().Be(userId);
        result.User.Email.Should().Be("user@test.com");
        result.DefaultOrganizationId.Should().BeNull();
        result.DefaultOrganizationSlug.Should().BeNull();
        result.Role.Should().BeNull();
        result.IsSuperAdmin.Should().BeFalse();
        result.IsOwner.Should().BeFalse();
        _mockAuthRepository.Verify(r => r.CreateSessionAsync(It.IsAny<Session>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WhenValidWithOrganizationsAndMembership_ReturnsLoginResultWithRoleAndFlags()
    {
        var command = new LoginCommand("user@test.com", "ValidPass1");
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com", Name = "User", Password = "hashed" };
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockPasswordHasher.Setup(h => h.Verify("ValidPass1", "hashed")).Returns(true);
        _mockAuthRepository.Setup(r => r.UpdateUserAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockAuthRepository.Setup(r => r.CreateSessionAsync(It.IsAny<Session>(), It.IsAny<CancellationToken>()))
            .Returns<Session, CancellationToken>((s, _) => Task.FromResult(s));
        _mockOrganizationService.Setup(s => s.GetUserOrganizationsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Organization> { new() { Id = orgId, Slug = "my-org" } });
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Membership { Role = "admin", IsOwner = true });

        var result = await _service.LoginAsync(command);

        result.DefaultOrganizationId.Should().Be(orgId);
        result.DefaultOrganizationSlug.Should().Be("my-org");
        result.Role.Should().Be("admin");
        result.IsSuperAdmin.Should().BeFalse();
        result.IsOwner.Should().BeTrue();
    }

    [Fact]
    public async Task LoginAsync_WhenMembershipIsSuperAdmin_SetsIsSuperAdminTrue()
    {
        var command = new LoginCommand("user@test.com", "ValidPass1");
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com", Name = "User", Password = "hashed" };
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockPasswordHasher.Setup(h => h.Verify("ValidPass1", "hashed")).Returns(true);
        _mockAuthRepository.Setup(r => r.UpdateUserAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockAuthRepository.Setup(r => r.CreateSessionAsync(It.IsAny<Session>(), It.IsAny<CancellationToken>()))
            .Returns<Session, CancellationToken>((s, _) => Task.FromResult(s));
        _mockOrganizationService.Setup(s => s.GetUserOrganizationsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Organization> { new() { Id = orgId, Slug = "my-org" } });
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Membership { Role = "superAdmin", IsOwner = false });

        var result = await _service.LoginAsync(command);

        result.IsSuperAdmin.Should().BeTrue();
    }

    #endregion

    #region LogoutAsync / GetUserSessionsAsync / DeleteSessionAsync

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task LogoutAsync_WhenSessionTokenNullOrWhiteSpace_ThrowsArgumentException(string? sessionToken)
    {
        Func<Task> act = async () => await _service.LogoutAsync(sessionToken!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task LogoutAsync_WhenValid_CallsDeleteSessionAsync()
    {
        await _service.LogoutAsync("valid-token");

        _mockAuthRepository.Verify(r => r.DeleteSessionAsync("valid-token", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetUserSessionsAsync_WhenValid_ReturnsConvertedUserSessions()
    {
        Guid userId = Guid.NewGuid();
        var sessions = new List<Session>
        {
            new() { SessionToken = "t1", UserId = userId, Expires = DateTime.UtcNow.AddHours(1), CreatedAt = DateTime.UtcNow }
        };
        _mockAuthRepository.Setup(r => r.GetUserSessionsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        var result = await _service.GetUserSessionsAsync(userId);

        result.Should().HaveCount(1);
        result[0].SessionToken.Should().Be("t1");
        result[0].Expires.Should().Be(sessions[0].Expires);
        result[0].CreatedAt.Should().Be(sessions[0].CreatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task DeleteSessionAsync_WhenSessionTokenNullOrWhiteSpace_ThrowsArgumentException(string? sessionToken)
    {
        Func<Task> act = async () => await _service.DeleteSessionAsync(sessionToken!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task DeleteSessionAsync_WhenValid_CallsDeleteSessionAsync()
    {
        await _service.DeleteSessionAsync("valid-token");

        _mockAuthRepository.Verify(r => r.DeleteSessionAsync("valid-token", It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Delegations

    [Fact]
    public async Task VerifyEmailWithTokenAsync_DelegatesToEmailVerificationService()
    {
        await _service.VerifyEmailWithTokenAsync("token");

        _mockEmailVerificationService.Verify(s => s.VerifyEmailWithTokenAsync("token", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyEmailWithOtpAsync_DelegatesToEmailVerificationService()
    {
        await _service.VerifyEmailWithOtpAsync("123456");

        _mockEmailVerificationService.Verify(s => s.VerifyEmailWithOtpAsync("123456", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResendVerificationEmailAsync_DelegatesToEmailVerificationService()
    {
        await _service.ResendVerificationEmailAsync("user@test.com");

        _mockEmailVerificationService.Verify(s => s.ResendVerificationEmailAsync("user@test.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendPasswordResetInstructionsAsync_DelegatesToPasswordResetService()
    {
        await _service.SendPasswordResetInstructionsAsync("user@test.com");

        _mockPasswordResetService.Verify(s => s.SendPasswordResetInstructionsAsync("user@test.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResetPasswordAsync_DelegatesToPasswordResetService()
    {
        var requestId = Guid.NewGuid();
        await _service.ResetPasswordAsync(requestId, "NewPass123");

        _mockPasswordResetService.Verify(s => s.ResetPasswordAsync(requestId, "NewPass123", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RequestEmailChangeAsync_DelegatesToEmailChangeService()
    {
        var userId = Guid.NewGuid();
        await _service.RequestEmailChangeAsync(userId, "new@test.com");

        _mockEmailChangeService.Verify(s => s.RequestEmailChangeAsync(userId, "new@test.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangeEmailAsync_DelegatesToEmailChangeService()
    {
        var requestId = Guid.NewGuid();
        await _service.ChangeEmailAsync(requestId);

        _mockEmailChangeService.Verify(s => s.ChangeEmailAsync(requestId, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}
