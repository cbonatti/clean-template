using FluentAssertions;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Invitations.Queries.GetAcceptedInvitations;
using MyTemplaceX.Application.Services.Invitations;
using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.Application.Tests.Services;

public class InvitationAcceptanceServiceTests
{
    private readonly Mock<IInvitationRepository> _mockInvitationRepository;
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<IOrganizationRepository> _mockOrganizationRepository;
    private readonly Mock<IMembershipRepository> _mockMembershipRepository;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<ILogger<InvitationAcceptanceService>> _mockLogger;
    private readonly InvitationAcceptanceService _service;

    public InvitationAcceptanceServiceTests()
    {
        _mockInvitationRepository = new Mock<IInvitationRepository>();
        _mockUserRepository = new Mock<IUserRepository>();
        _mockOrganizationRepository = new Mock<IOrganizationRepository>();
        _mockMembershipRepository = new Mock<IMembershipRepository>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockLogger = new Mock<ILogger<InvitationAcceptanceService>>();

        _mockUnitOfWork
            .Setup(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>(async (action, _) => await action());

        _service = new InvitationAcceptanceService(
            _mockInvitationRepository.Object,
            _mockUserRepository.Object,
            _mockOrganizationRepository.Object,
            _mockMembershipRepository.Object,
            _mockUnitOfWork.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task AcceptInvitationAsync_WhenUserNotFound_ThrowsInvalidOperationException()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        string userEmail = "user@test.com";

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Func<Task> act = async () => await _service.AcceptInvitationAsync(invitationId, userId, userEmail);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*User account not found*");
    }

    [Fact]
    public async Task AcceptInvitationAsync_WhenInvitationNotFound_ThrowsInvalidOperationException()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationRepository.Setup(r => r.GetInvitationByIdWithoutOrgCheckAsync(invitationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invitation?)null);

        Func<Task> act = async () => await _service.AcceptInvitationAsync(invitationId, userId, "user@test.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Invitation not found*");
    }

    [Fact]
    public async Task AcceptInvitationAsync_WhenInvitationRevoked_ThrowsInvalidOperationException()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com" };
        Invitation invitation = new() { Id = invitationId, Email = "user@test.com", OrganizationId = orgId, Status = "revoked" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationRepository.Setup(r => r.GetInvitationByIdWithoutOrgCheckAsync(invitationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        Func<Task> act = async () => await _service.AcceptInvitationAsync(invitationId, userId, "user@test.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*invitation has been revoked*");
    }

    [Fact]
    public async Task AcceptInvitationAsync_WhenValid_CreatesMembershipAndReturnsInvitationAccepted()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com" };
        Invitation invitation = new() { Id = invitationId, Email = "user@test.com", OrganizationId = orgId, Status = "pending", Role = "member" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationRepository.Setup(r => r.GetInvitationByIdWithoutOrgCheckAsync(invitationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);
        _mockOrganizationRepository.Setup(r => r.GetSlugAsync(orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("my-org");
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Membership?)null);
        _mockMembershipRepository.Setup(r => r.CreateMembershipAsync(It.IsAny<Membership>(), It.IsAny<CancellationToken>()))
            .Returns<Membership, CancellationToken>((m, _) => Task.FromResult(m));

        InvitationAccepted result = await _service.AcceptInvitationAsync(invitationId, userId, "user@test.com");

        result.OrganizationSlug.Should().Be("my-org");
        result.OrganizationId.Should().Be(orgId);
        result.Role.Should().Be("member");
        _mockInvitationRepository.Verify(r => r.UpdateInvitationStatusAsync(invitationId, "accepted", It.IsAny<CancellationToken>()), Times.Once);
        _mockMembershipRepository.Verify(r => r.CreateMembershipAsync(It.Is<Membership>(m =>
            m.UserId == userId && m.OrganizationId == orgId && m.Role == "member"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AcceptInvitationAsync_WhenInvitationAlreadyAccepted_ThrowsInvalidOperationException()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com" };
        Invitation invitation = new() { Id = invitationId, Email = "user@test.com", OrganizationId = orgId, Status = "accepted" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationRepository.Setup(r => r.GetInvitationByIdWithoutOrgCheckAsync(invitationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        Func<Task> act = async () => await _service.AcceptInvitationAsync(invitationId, userId, "user@test.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already been accepted*");
    }

    [Fact]
    public async Task AcceptInvitationAsync_WhenUserEmailParamDoesNotMatchInvitation_ThrowsInvalidOperationException()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "other@test.com" };
        Invitation invitation = new() { Id = invitationId, Email = "invited@test.com", OrganizationId = orgId, Status = "pending" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationRepository.Setup(r => r.GetInvitationByIdWithoutOrgCheckAsync(invitationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        Func<Task> act = async () => await _service.AcceptInvitationAsync(invitationId, userId, "different@test.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*sent to a different email address*");
    }

    [Fact]
    public async Task AcceptInvitationAsync_WhenUserAccountEmailDoesNotMatchInvitation_ThrowsInvalidOperationException()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "account@different.com" };
        Invitation invitation = new() { Id = invitationId, Email = "invited@test.com", OrganizationId = orgId, Status = "pending" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationRepository.Setup(r => r.GetInvitationByIdWithoutOrgCheckAsync(invitationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        Func<Task> act = async () => await _service.AcceptInvitationAsync(invitationId, userId, "invited@test.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*account email does not match*");
    }

    [Fact]
    public async Task AcceptInvitationAsync_WhenOrganizationSlugNull_ThrowsInvalidOperationException()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com" };
        Invitation invitation = new() { Id = invitationId, Email = "user@test.com", OrganizationId = orgId, Status = "pending" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationRepository.Setup(r => r.GetInvitationByIdWithoutOrgCheckAsync(invitationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);
        _mockOrganizationRepository.Setup(r => r.GetSlugAsync(orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        Func<Task> act = async () => await _service.AcceptInvitationAsync(invitationId, userId, "user@test.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Organization not found");
    }

    [Fact]
    public async Task AcceptInvitationAsync_WhenMembershipAlreadyExists_DoesNotCreateDuplicate()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        User user = new() { Id = userId, Email = "user@test.com" };
        Invitation invitation = new() { Id = invitationId, Email = "user@test.com", OrganizationId = orgId, Status = "pending", Role = "ADMIN" };
        Membership existingMembership = new() { Id = Guid.NewGuid(), UserId = userId, OrganizationId = orgId, Role = "MEMBER" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationRepository.Setup(r => r.GetInvitationByIdWithoutOrgCheckAsync(invitationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);
        _mockOrganizationRepository.Setup(r => r.GetSlugAsync(orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("my-org");
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingMembership);

        InvitationAccepted result = await _service.AcceptInvitationAsync(invitationId, userId, "user@test.com");

        result.OrganizationSlug.Should().Be("my-org");
        result.OrganizationId.Should().Be(orgId);
        result.Role.Should().Be("ADMIN");
        _mockInvitationRepository.Verify(r => r.UpdateInvitationStatusAsync(invitationId, "accepted", It.IsAny<CancellationToken>()), Times.Once);
        _mockMembershipRepository.Verify(r => r.CreateMembershipAsync(It.IsAny<Membership>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
