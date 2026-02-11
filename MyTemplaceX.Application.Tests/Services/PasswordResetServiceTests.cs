using FluentAssertions;
using MyTemplaceX.Application.Abstractions.Email;
using MyTemplaceX.Application.Abstractions.Encryptions;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Auths.Helpers;
using MyTemplaceX.Domain.Entities;
using MyTemplaceX.Domain.Exceptions;
using Microsoft.Extensions.Options;
using Moq;

namespace MyTemplaceX.Application.Tests.Services;

public class PasswordResetServiceTests
{
    private readonly Mock<IAuthRepository> _mockAuthRepository;
    private readonly Mock<IEmailSender> _mockEmailSender;
    private readonly Mock<IPasswordHasher> _mockPasswordHasher;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly AuthOptions _authOptions;
    private readonly AuthLinkBuilder _authLinkBuilder;
    private readonly PasswordResetService _service;

    public PasswordResetServiceTests()
    {
        _mockAuthRepository = new Mock<IAuthRepository>();
        _mockEmailSender = new Mock<IEmailSender>();
        _mockPasswordHasher = new Mock<IPasswordHasher>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _authOptions = new AuthOptions
        {
            FrontendUrl = "https://app.test.com",
            PasswordResetExpiryHours = 6,
            MinimumPasswordLength = 8
        };
        _authLinkBuilder = new AuthLinkBuilder(_authOptions);
        _mockUnitOfWork.Setup(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>(async (f, _) => await f());

        _service = new PasswordResetService(
            _mockAuthRepository.Object,
            _mockEmailSender.Object,
            _mockPasswordHasher.Object,
            _mockUnitOfWork.Object,
            Microsoft.Extensions.Options.Options.Create(_authOptions),
            _authLinkBuilder);
    }

    [Fact]
    public async Task SendPasswordResetInstructionsAsync_WhenUserNotFound_DoesNothing()
    {
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("nonexistent@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await _service.SendPasswordResetInstructionsAsync("nonexistent@test.com");

        _mockAuthRepository.Verify(r => r.CreateResetPasswordRequestAsync(It.IsAny<ResetPasswordRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockEmailSender.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenRequestNotFound_ThrowsNotFoundException()
    {
        _mockAuthRepository.Setup(r => r.GetResetPasswordRequestByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ResetPasswordRequest?)null);

        Func<Task> act = async () => await _service.ResetPasswordAsync(Guid.NewGuid(), "NewPass123");

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*Reset password request not found*");
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenRequestExpired_ThrowsInvalidOperationException()
    {
        ResetPasswordRequest request = new()
        {
            Id = Guid.NewGuid(),
            Email = "user@test.com",
            Expires = DateTime.UtcNow.AddHours(-1)
        };
        _mockAuthRepository.Setup(r => r.GetResetPasswordRequestByIdAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        Func<Task> act = async () => await _service.ResetPasswordAsync(request.Id, "NewPass123");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*expired*");
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenPasswordInvalid_ThrowsArgumentException()
    {
        ResetPasswordRequest request = new()
        {
            Id = Guid.NewGuid(),
            Email = "user@test.com",
            Expires = DateTime.UtcNow.AddHours(1)
        };
        User user = new() { Email = "user@test.com" };
        _mockAuthRepository.Setup(r => r.GetResetPasswordRequestByIdAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        Func<Task> act = async () => await _service.ResetPasswordAsync(request.Id, "short");

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenValid_UpdatesPassword()
    {
        Guid requestId = Guid.NewGuid();
        ResetPasswordRequest request = new()
        {
            Id = requestId,
            Email = "user@test.com",
            Expires = DateTime.UtcNow.AddHours(1)
        };
        User user = new() { Email = "user@test.com", Password = "old" };
        _mockAuthRepository.Setup(r => r.GetResetPasswordRequestByIdAsync(requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockPasswordHasher.Setup(h => h.Hash("NewPass123", It.IsAny<int>())).Returns("hashed");

        await _service.ResetPasswordAsync(requestId, "NewPass123");

        _mockAuthRepository.Verify(r => r.UpdateUserAsync(It.Is<User>(u => u.Password == "hashed"), It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.ExpireResetPasswordRequestAsync(requestId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendPasswordResetInstructionsAsync_WhenEmailNullOrWhiteSpace_ThrowsArgumentException(string? email)
    {
        Func<Task> act = async () => await _service.SendPasswordResetInstructionsAsync(email!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task SendPasswordResetInstructionsAsync_WhenUserHasNoEmail_DoesNothing()
    {
        User user = new() { Email = null, Name = "User" };
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("noemail@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        await _service.SendPasswordResetInstructionsAsync("noemail@test.com");

        _mockAuthRepository.Verify(r => r.CreateResetPasswordRequestAsync(It.IsAny<ResetPasswordRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockEmailSender.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendPasswordResetInstructionsAsync_WhenValid_DeletesPreviousRequestCreatesNewAndSendsEmail()
    {
        User user = new() { Email = "user@test.com", Name = "User" };
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockUnitOfWork.Setup(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>(async (f, _) => await f());
        _mockAuthRepository.Setup(r => r.CreateResetPasswordRequestAsync(It.IsAny<ResetPasswordRequest>(), It.IsAny<CancellationToken>()))
            .Returns<ResetPasswordRequest, CancellationToken>((req, _) => Task.FromResult(req));

        await _service.SendPasswordResetInstructionsAsync("user@test.com");

        _mockAuthRepository.Verify(r => r.DeleteResetPasswordRequestAsync("user@test.com", It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.CreateResetPasswordRequestAsync(It.IsAny<ResetPasswordRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockEmailSender.Verify(e => e.SendEmailAsync("user@test.com", "Reset password instructions", It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ResetPasswordAsync_WhenNewPasswordNullOrWhiteSpace_ThrowsArgumentException(string? newPassword)
    {
        var request = new ResetPasswordRequest { Id = Guid.NewGuid(), Email = "user@test.com", Expires = DateTime.UtcNow.AddHours(1) };
        _mockAuthRepository.Setup(r => r.GetResetPasswordRequestByIdAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        Func<Task> act = async () => await _service.ResetPasswordAsync(request.Id, newPassword!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ResetPasswordAsync_WhenUserNotFound_ThrowsNotFoundException()
    {
        var requestId = Guid.NewGuid();
        var request = new ResetPasswordRequest { Id = requestId, Email = "user@test.com", Expires = DateTime.UtcNow.AddHours(1) };
        _mockAuthRepository.Setup(r => r.GetResetPasswordRequestByIdAsync(requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _mockAuthRepository.Setup(r => r.GetUserByEmailAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Func<Task> act = async () => await _service.ResetPasswordAsync(requestId, "NewPass123");

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*User not found*");
    }
}
