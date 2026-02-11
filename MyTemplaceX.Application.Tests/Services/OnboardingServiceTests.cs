using FluentAssertions;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Invitations;
using MyTemplaceX.Application.Services.Organizations;
using MyTemplaceX.Application.Services.Users;
using MyTemplaceX.Application.Users.Commands.CompleteOnboarding;
using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.Application.Tests.Services;

public class OnboardingServiceTests
{
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<IOrganizationService> _mockOrganizationService;
    private readonly Mock<IInvitationService> _mockInvitationService;
    private readonly Mock<IInvitationRepository> _mockInvitationRepository;
    private readonly Mock<IMembershipRepository> _mockMembershipRepository;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<ILogger<OnboardingService>> _mockLogger;
    private readonly OnboardingService _service;

    public OnboardingServiceTests()
    {
        _mockUserRepository = new Mock<IUserRepository>();
        _mockOrganizationService = new Mock<IOrganizationService>();
        _mockInvitationService = new Mock<IInvitationService>();
        _mockInvitationRepository = new Mock<IInvitationRepository>();
        _mockMembershipRepository = new Mock<IMembershipRepository>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockLogger = new Mock<ILogger<OnboardingService>>();

        _service = new OnboardingService(
            _mockUserRepository.Object,
            _mockOrganizationService.Object,
            _mockInvitationService.Object,
            _mockInvitationRepository.Object,
            _mockMembershipRepository.Object,
            _mockUnitOfWork.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task CompleteOnboardingAsync_WhenUserNotFound_ThrowsInvalidOperationException()
    {
        Guid userId = Guid.NewGuid();
        CompleteOnboardingCommand command = new(
            new List<string> { "profile" },
            new ProfileStepCommand("update", null, "Test User", null),
            null,
            null,
            null);

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Func<Task> act = async () => await _service.CompleteOnboardingAsync(userId, command);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*User with id {userId} not found*");
    }

    [Fact]
    public async Task CompleteOnboardingAsync_WhenUserEmailIsNull_ThrowsInvalidOperationException()
    {
        Guid userId = Guid.NewGuid();
        User user = new() { Id = userId, Email = null };
        CompleteOnboardingCommand command = new(
            new List<string> { "profile" },
            new ProfileStepCommand("update", null, "Test", null),
            null,
            null,
            null);

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        Func<Task> act = async () => await _service.CompleteOnboardingAsync(userId, command);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*User email is required for onboarding*");
    }

    [Fact]
    public async Task CompleteOnboardingAsync_WithProfileStep_UpdatesUserAndReturnsRedirect()
    {
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "user@test.com",
            Name = "Old",
            Phone = null,
            Image = null,
            CompletedOnboarding = false
        };
        CompleteOnboardingCommand command = new(
            new List<string> { "profile" },
            new ProfileStepCommand("update", "profile-images:img.png", "New Name", "+123"),
            null,
            null,
            null);

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockUserRepository.Setup(r => r.UpdateUserAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns<User, CancellationToken>((u, _) => Task.FromResult(u));
        _mockMembershipRepository.Setup(r => r.GetUserMembershipOrganizationIdsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());

        string result = await _service.CompleteOnboardingAsync(userId, command);

        result.Should().Be("/dashboard/organizations");
        _mockUserRepository.Verify(r => r.UpdateUserAsync(It.Is<User>(u =>
            u.Name == "New Name" && u.Phone == "+123" && u.Image == "profile-images:img.png" && u.CompletedOnboarding), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task CompleteOnboardingAsync_WithOrganizationStep_CreatesOrganizationAndMembership()
    {
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com" };
        Organization organization = new() { Id = orgId, Slug = "my-org", Name = "My Org" };

        CompleteOnboardingCommand command = new(
            new List<string> { "organization" },
            null,
            new OrganizationStepCommand("My Org", "my-org", null),
            null,
            null);

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockOrganizationService.Setup(s => s.SlugIsAvailableAsync("my-org", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockOrganizationService.Setup(s => s.CreateOrganizationAsync(It.IsAny<MyTemplaceX.Application.Organizations.Commands.CreateOrganization.CreateOrganizationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(organization);
        _mockMembershipRepository.Setup(r => r.CreateMembershipAsync(It.IsAny<Membership>(), It.IsAny<CancellationToken>()))
            .Returns<Membership, CancellationToken>((m, _) => Task.FromResult(m));
        _mockMembershipRepository.Setup(r => r.GetUserMembershipOrganizationIdsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { orgId });
        _mockOrganizationService.Setup(s => s.GetOrganizationByIdAsync(orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(organization);

        string result = await _service.CompleteOnboardingAsync(userId, command);

        result.Should().Be("/dashboard/organizations/my-org/home");
        _mockOrganizationService.Verify(s => s.CreateOrganizationAsync(It.IsAny<MyTemplaceX.Application.Organizations.Commands.CreateOrganization.CreateOrganizationCommand>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockMembershipRepository.Verify(r => r.CreateMembershipAsync(It.Is<Membership>(m =>
            m.UserId == userId && m.OrganizationId == orgId && m.IsOwner), It.IsAny<CancellationToken>()), Times.Once);
    }
}
