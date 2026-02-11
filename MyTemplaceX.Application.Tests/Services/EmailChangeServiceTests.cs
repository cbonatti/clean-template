using FluentAssertions;
using MyTemplaceX.Application.Abstractions.Email;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Auths.Helpers;
using MyTemplaceX.Domain.Entities;
using MyTemplaceX.Domain.Exceptions;
using Microsoft.Extensions.Options;
using Moq;

namespace MyTemplaceX.Application.Tests.Services;

public class EmailChangeServiceTests
{
    private readonly Mock<IAuthRepository> _mockAuthRepository;
    private readonly Mock<IEmailSender> _mockEmailSender;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly AuthOptions _authOptions;
    private readonly AuthLinkBuilder _authLinkBuilder;
    private readonly EmailChangeService _service;

    public EmailChangeServiceTests()
    {
        _mockAuthRepository = new Mock<IAuthRepository>();
        _mockEmailSender = new Mock<IEmailSender>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _authOptions = new AuthOptions
        {
            FrontendUrl = "https://app.test.com",
            EmailChangeExpiryHours = 6
        };
        _authLinkBuilder = new AuthLinkBuilder(_authOptions);
        _mockUnitOfWork.Setup(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>(async (f, _) => await f());

        _service = new EmailChangeService(
            _mockAuthRepository.Object,
            _mockEmailSender.Object,
            _mockUnitOfWork.Object,
            Microsoft.Extensions.Options.Options.Create(_authOptions),
            _authLinkBuilder);
    }

    [Fact]
    public async Task RequestEmailChangeAsync_WhenUserNotFound_ThrowsNotFoundException()
    {
        Guid userId = Guid.NewGuid();
        _mockAuthRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Func<Task> act = async () => await _service.RequestEmailChangeAsync(userId, "new@test.com");

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*User not found*");
    }

    [Fact]
    public async Task RequestEmailChangeAsync_WhenEmailTaken_ThrowsInvalidOperationException()
    {
        Guid userId = Guid.NewGuid();
        User user = new() { Id = userId };
        _mockAuthRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockAuthRepository.Setup(r => r.UserExistsByEmailAsync("taken@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Func<Task> act = async () => await _service.RequestEmailChangeAsync(userId, "taken@test.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already taken*");
    }

    [Fact]
    public async Task ChangeEmailAsync_WhenRequestNotFound_ThrowsNotFoundException()
    {
        _mockAuthRepository.Setup(r => r.GetChangeEmailRequestByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ChangeEmailRequest?)null);

        Func<Task> act = async () => await _service.ChangeEmailAsync(Guid.NewGuid());

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*Change email request not found*");
    }

    [Fact]
    public async Task ChangeEmailAsync_WhenRequestExpired_ThrowsInvalidOperationException()
    {
        ChangeEmailRequest request = new()
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Email = "new@test.com",
            Expires = DateTime.UtcNow.AddHours(-1)
        };
        _mockAuthRepository.Setup(r => r.GetChangeEmailRequestByIdAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        Func<Task> act = async () => await _service.ChangeEmailAsync(request.Id);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*expired*");
    }

    [Fact]
    public async Task ChangeEmailAsync_WhenValid_UpdatesUserEmail()
    {
        Guid userId = Guid.NewGuid();
        Guid requestId = Guid.NewGuid();
        ChangeEmailRequest request = new()
        {
            Id = requestId,
            UserId = userId,
            Email = "new@test.com",
            Expires = DateTime.UtcNow.AddHours(1)
        };
        User user = new() { Id = userId, Email = "old@test.com" };
        _mockAuthRepository.Setup(r => r.GetChangeEmailRequestByIdAsync(requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _mockAuthRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        await _service.ChangeEmailAsync(requestId);

        _mockAuthRepository.Verify(r => r.UpdateUserAsync(It.Is<User>(u => u.Email == "new@test.com" && u.EmailVerified == null), It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.DeleteChangeEmailRequestAsync("new@test.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RequestEmailChangeAsync_WhenNewEmailNullOrWhiteSpace_ThrowsArgumentException(string? newEmail)
    {
        Guid userId = Guid.NewGuid();
        _mockAuthRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = userId });

        Func<Task> act = async () => await _service.RequestEmailChangeAsync(userId, newEmail!);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task RequestEmailChangeAsync_WhenValid_DeletesPreviousRequestCreatesNewAndSendsEmail()
    {
        Guid userId = Guid.NewGuid();
        User user = new() { Id = userId, Name = "User" };
        _mockAuthRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockAuthRepository.Setup(r => r.UserExistsByEmailAsync("new@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockUnitOfWork.Setup(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>(async (f, _) => await f());
        _mockAuthRepository.Setup(r => r.CreateChangeEmailRequestAsync(It.IsAny<ChangeEmailRequest>(), It.IsAny<CancellationToken>()))
            .Returns<ChangeEmailRequest, CancellationToken>((req, _) => Task.FromResult(req));

        await _service.RequestEmailChangeAsync(userId, "new@test.com");

        _mockAuthRepository.Verify(r => r.DeleteChangeEmailRequestAsync("new@test.com", It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.CreateChangeEmailRequestAsync(It.Is<ChangeEmailRequest>(r => r.Email == "new@test.com" && r.UserId == userId), It.IsAny<CancellationToken>()), Times.Once);
        _mockEmailSender.Verify(e => e.SendEmailAsync("new@test.com", "Confirm email change", It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangeEmailAsync_WhenUserNotFound_ThrowsNotFoundException()
    {
        var requestId = Guid.NewGuid();
        var request = new ChangeEmailRequest { Id = requestId, UserId = Guid.NewGuid(), Email = "new@test.com", Expires = DateTime.UtcNow.AddHours(1) };
        _mockAuthRepository.Setup(r => r.GetChangeEmailRequestByIdAsync(requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _mockAuthRepository.Setup(r => r.GetUserByIdAsync(request.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Func<Task> act = async () => await _service.ChangeEmailAsync(requestId);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*User not found*");
    }
}
