using FluentAssertions;
using MyTemplaceX.Application.Abstractions.Email;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Auths.Helpers;
using MyTemplaceX.Domain.Entities;
using MyTemplaceX.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace MyTemplaceX.Application.Tests.Services;

public class EmailVerificationServiceTests
{
    private readonly Mock<IAuthRepository> _mockAuthRepository;
    private readonly Mock<IEmailSender> _mockEmailSender;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly AuthOptions _authOptions;
    private readonly AuthLinkBuilder _authLinkBuilder;
    private readonly Mock<ILogger<EmailVerificationService>> _mockLogger;
    private readonly EmailVerificationService _service;

    public EmailVerificationServiceTests()
    {
        _mockAuthRepository = new Mock<IAuthRepository>();
        _mockEmailSender = new Mock<IEmailSender>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _authOptions = new AuthOptions
        {
            FrontendUrl = "https://app.test.com",
            AuthSecret = "test-secret",
            EmailVerificationExpiryHours = 24,
            AppName = "TestApp"
        };
        _authLinkBuilder = new AuthLinkBuilder(_authOptions);
        _mockLogger = new Mock<ILogger<EmailVerificationService>>();

        _service = new EmailVerificationService(
            _mockAuthRepository.Object,
            _mockEmailSender.Object,
            _mockUnitOfWork.Object,
            Microsoft.Extensions.Options.Options.Create(_authOptions),
            _authLinkBuilder,
            _mockLogger.Object);
    }

    [Fact]
    public async Task VerifyEmailWithTokenAsync_WhenTokenNotFound_ThrowsNotFoundException()
    {
        _mockAuthRepository.Setup(r => r.GetVerificationTokenAsync("invalid", It.IsAny<CancellationToken>()))
            .ReturnsAsync((VerificationToken?)null);

        Func<Task> act = async () => await _service.VerifyEmailWithTokenAsync("invalid");

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*Verification token not found*");
    }

    [Fact]
    public async Task VerifyEmailWithOtpAsync_WhenOtpInvalid_ThrowsNotFoundException()
    {
        _mockAuthRepository.Setup(r => r.GetVerificationTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((VerificationToken?)null);

        Func<Task> act = async () => await _service.VerifyEmailWithOtpAsync("000000");

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*Invalid verification code*");
    }

    [Fact]
    public async Task ResendVerificationEmailAsync_WhenUserNotFound_DoesNothing()
    {
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("nonexistent@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await _service.ResendVerificationEmailAsync("nonexistent@test.com");

        _mockEmailSender.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResendVerificationEmailAsync_WhenUserAlreadyVerified_DoesNothing()
    {
        User user = new() { Email = "user@test.com", EmailVerified = DateTime.UtcNow };
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        await _service.ResendVerificationEmailAsync("user@test.com");

        _mockAuthRepository.Verify(r => r.CreateVerificationTokenAsync(It.IsAny<VerificationToken>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendVerificationEmailAsync_CreatesTokenAndSendsEmail()
    {
        _mockAuthRepository.Setup(r => r.CreateVerificationTokenAsync(It.IsAny<VerificationToken>(), It.IsAny<CancellationToken>()))
            .Returns<VerificationToken, CancellationToken>((t, _) => Task.FromResult(t));

        await _service.SendVerificationEmailAsync("user@test.com", "Test User");

        _mockAuthRepository.Verify(r => r.CreateVerificationTokenAsync(It.Is<VerificationToken>(t =>
            t.Identifier == "user@test.com" && !string.IsNullOrEmpty(t.Token)), It.IsAny<CancellationToken>()), Times.Once);
        _mockEmailSender.Verify(e => e.SendEmailAsync("user@test.com", "Verify email address", It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task VerifyEmailWithTokenAsync_WhenTokenNullOrWhiteSpace_ThrowsArgumentException(string? token)
    {
        Func<Task> act = async () => await _service.VerifyEmailWithTokenAsync(token!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task VerifyEmailWithTokenAsync_WhenUserNotFound_ThrowsNotFoundException()
    {
        var verificationToken = new VerificationToken { Identifier = "user@test.com", Token = "hashed", Expires = DateTime.UtcNow.AddHours(1) };
        _mockAuthRepository.Setup(r => r.GetVerificationTokenAsync("valid-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(verificationToken);
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Func<Task> act = async () => await _service.VerifyEmailWithTokenAsync("valid-token");

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*User not found*");
    }

    [Fact]
    public async Task VerifyEmailWithTokenAsync_WhenUserAlreadyVerified_ReturnsWithoutUpdating()
    {
        var verificationToken = new VerificationToken { Identifier = "user@test.com", Token = "hashed", Expires = DateTime.UtcNow.AddHours(1) };
        User user = new() { Email = "user@test.com", Name = "User", EmailVerified = DateTime.UtcNow.AddDays(-1) };
        _mockAuthRepository.Setup(r => r.GetVerificationTokenAsync("valid-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(verificationToken);
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        await _service.VerifyEmailWithTokenAsync("valid-token");

        _mockAuthRepository.Verify(r => r.UpdateUserAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockUnitOfWork.Verify(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task VerifyEmailWithTokenAsync_WhenTokenExpired_ThrowsInvalidOperationException()
    {
        var verificationToken = new VerificationToken { Identifier = "user@test.com", Token = "hashed", Expires = DateTime.UtcNow.AddHours(-1) };
        User user = new() { Email = "user@test.com", Name = "User" };
        _mockAuthRepository.Setup(r => r.GetVerificationTokenAsync("expired-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(verificationToken);
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        Func<Task> act = async () => await _service.VerifyEmailWithTokenAsync("expired-token");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Verification token has expired*");
    }

    [Fact]
    public async Task VerifyEmailWithTokenAsync_WhenValid_ExecutesUpdateAndExpireAndDeleteCalls()
    {
        var verificationToken = new VerificationToken { Identifier = "user@test.com", Token = "hashed", Expires = DateTime.UtcNow.AddHours(1) };
        User user = new() { Email = "user@test.com", Name = "User" };
        _mockAuthRepository.Setup(r => r.GetVerificationTokenAsync("valid-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(verificationToken);
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockUnitOfWork.Setup(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>(async (f, _) => await f());

        await _service.VerifyEmailWithTokenAsync("valid-token");

        _mockAuthRepository.Verify(r => r.UpdateUserAsync(It.Is<User>(u => u.EmailVerified.HasValue), It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.ExpireVerificationTokenAsync("user@test.com", It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.DeleteResetPasswordRequestAsync("user@test.com", It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.DeleteChangeEmailRequestAsync("user@test.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyEmailWithTokenAsync_WhenValid_SendsWelcomeEmail()
    {
        var verificationToken = new VerificationToken { Identifier = "user@test.com", Token = "hashed", Expires = DateTime.UtcNow.AddHours(1) };
        User user = new() { Email = "user@test.com", Name = "User" };
        _mockAuthRepository.Setup(r => r.GetVerificationTokenAsync("valid-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(verificationToken);
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockUnitOfWork.Setup(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>(async (f, _) => await f());

        await _service.VerifyEmailWithTokenAsync("valid-token");

        _mockEmailSender.Verify(e => e.SendEmailAsync("user@test.com", "Welcome to TestApp", It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyEmailWithTokenAsync_WhenWelcomeEmailFails_DoesNotPropagateException()
    {
        var verificationToken = new VerificationToken { Identifier = "user@test.com", Token = "hashed", Expires = DateTime.UtcNow.AddHours(1) };
        User user = new() { Email = "user@test.com", Name = "User" };
        _mockAuthRepository.Setup(r => r.GetVerificationTokenAsync("valid-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(verificationToken);
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockUnitOfWork.Setup(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>(async (f, _) => await f());
        _mockEmailSender.Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP failed"));

        Func<Task> act = async () => await _service.VerifyEmailWithTokenAsync("valid-token");

        await act.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task VerifyEmailWithOtpAsync_WhenOtpNullOrWhiteSpace_ThrowsArgumentException(string? otp)
    {
        Func<Task> act = async () => await _service.VerifyEmailWithOtpAsync(otp!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task VerifyEmailWithOtpAsync_WhenAuthSecretNotConfigured_ThrowsInvalidOperationException()
    {
        var options = new AuthOptions { FrontendUrl = "https://app.test.com", AuthSecret = null, EmailVerificationExpiryHours = 24 };
        var serviceWithNoSecret = new EmailVerificationService(
            _mockAuthRepository.Object,
            _mockEmailSender.Object,
            _mockUnitOfWork.Object,
            Microsoft.Extensions.Options.Options.Create(options),
            new AuthLinkBuilder(options),
            _mockLogger.Object);

        Func<Task> act = async () => await serviceWithNoSecret.VerifyEmailWithOtpAsync("123456");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*AUTH_SECRET*");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ResendVerificationEmailAsync_WhenEmailNullOrWhiteSpace_ThrowsArgumentException(string? email)
    {
        Func<Task> act = async () => await _service.ResendVerificationEmailAsync(email!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ResendVerificationEmailAsync_WhenUserHasNoEmail_DoesNothing()
    {
        User user = new() { Email = null, Name = "User" };
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("noemail@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        await _service.ResendVerificationEmailAsync("noemail@test.com");

        _mockEmailSender.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendVerificationEmailAsync_WhenEmailNullOrWhiteSpace_ThrowsArgumentException(string? email)
    {
        Func<Task> act = async () => await _service.SendVerificationEmailAsync(email!, "User");

        await act.Should().ThrowAsync<ArgumentException>();
    }
}
