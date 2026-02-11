using FluentAssertions;
using MyTemplaceX.Application.Abstractions.Email;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Invitations.Commands.CreateInvitation;
using MyTemplaceX.Application.Invitations.Commands.UpdateInvitation;
using MyTemplaceX.Application.Invitations.Queries.GetAcceptedInvitations;
using MyTemplaceX.Application.Services.Invitations;
using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.Application.Tests.Services;

public class InvitationServiceTests
{
    private readonly Mock<IInvitationRepository> _mockInvitationRepo;
    private readonly Mock<IEmailSender> _mockEmailSender;
    private readonly Mock<ILogger<InvitationService>> _mockLogger;
    private readonly Mock<IOrganizationRepository> _mockOrganizationRepo;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<IInvitationAcceptanceService> _mockAcceptanceService;
    private readonly InvitationService _service;

    private static readonly Guid OrgId = Guid.NewGuid();

    public InvitationServiceTests()
    {
        _mockInvitationRepo = new Mock<IInvitationRepository>();
        _mockEmailSender = new Mock<IEmailSender>();
        _mockLogger = new Mock<ILogger<InvitationService>>();
        _mockOrganizationRepo = new Mock<IOrganizationRepository>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockAcceptanceService = new Mock<IInvitationAcceptanceService>();

        _mockUnitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _service = new InvitationService(
            _mockInvitationRepo.Object,
            _mockEmailSender.Object,
            _mockLogger.Object,
            _mockOrganizationRepo.Object,
            _mockUnitOfWork.Object,
            _mockAcceptanceService.Object);
    }

    // ──────────────────────────────────────────────
    // 1. GetInvitationByIdAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task GetInvitationByIdAsync_WhenExists_ReturnsInvitation()
    {
        Guid id = Guid.NewGuid();
        Invitation invitation = new() { Id = id, OrganizationId = OrgId, Email = "a@b.com" };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        Invitation? result = await _service.GetInvitationByIdAsync(id, OrgId);

        result.Should().BeSameAs(invitation);
    }

    [Fact]
    public async Task GetInvitationByIdAsync_WhenNotExists_ReturnsNull()
    {
        Guid id = Guid.NewGuid();

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invitation?)null);

        Invitation? result = await _service.GetInvitationByIdAsync(id, OrgId);

        result.Should().BeNull();
    }

    // ──────────────────────────────────────────────
    // 2. GetInvitationByTokenAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task GetInvitationByTokenAsync_WhenExists_ReturnsInvitation()
    {
        Guid token = Guid.NewGuid();
        Invitation invitation = new() { Id = Guid.NewGuid(), Token = token, Email = "a@b.com" };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByTokenAsync(token, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        Invitation? result = await _service.GetInvitationByTokenAsync(token);

        result.Should().BeSameAs(invitation);
    }

    [Fact]
    public async Task GetInvitationByTokenAsync_WhenNotExists_ReturnsNull()
    {
        Guid token = Guid.NewGuid();

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByTokenAsync(token, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invitation?)null);

        Invitation? result = await _service.GetInvitationByTokenAsync(token);

        result.Should().BeNull();
    }

    // ──────────────────────────────────────────────
    // 3. GetInvitationsByOrganizationIdAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task GetInvitationsByOrganizationIdAsync_ReturnsListFromRepository()
    {
        List<Invitation> invitations = [new() { Id = Guid.NewGuid(), Email = "a@b.com" }];

        _mockInvitationRepo
            .Setup(r => r.GetInvitationsByOrganizationIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitations);

        List<Invitation> result = await _service.GetInvitationsByOrganizationIdAsync(OrgId);

        result.Should().BeSameAs(invitations);
    }

    // ──────────────────────────────────────────────
    // 4. CanInviteAsync
    // ──────────────────────────────────────────────

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CanInviteAsync_DelegatesToRepository(bool canInvite)
    {
        _mockInvitationRepo
            .Setup(r => r.CanInviteAsync("a@b.com", OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(canInvite);

        bool result = await _service.CanInviteAsync("a@b.com", OrgId);

        result.Should().Be(canInvite);
    }

    // ──────────────────────────────────────────────
    // 5–8. CreateInvitationAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task CreateInvitationAsync_WhenCommandNull_ThrowsArgumentNullException()
    {
        Func<Task> act = async () => await _service.CreateInvitationAsync(OrgId, null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task CreateInvitationAsync_WhenNoPendingInvitation_CreatesNewAndCommits()
    {
        CreateInvitationCommand command = new("test@example.com", "ADMIN");
        Invitation created = new() { Id = Guid.NewGuid(), Email = "test@example.com", Role = "ADMIN", Status = "pending" };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationsByOrganizationIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _mockInvitationRepo
            .Setup(r => r.CreateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        Invitation result = await _service.CreateInvitationAsync(OrgId, command);

        result.Should().BeSameAs(created);
        _mockInvitationRepo.Verify(r => r.UpdateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockInvitationRepo.Verify(r => r.CreateInvitationAsync(
            It.Is<Invitation>(i =>
                i.Email == "test@example.com" &&
                i.Role == "ADMIN" &&
                i.Status == "pending" &&
                i.OrganizationId == OrgId),
            It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateInvitationAsync_WhenPendingInvitationExists_RevokesOldAndCreatesNew()
    {
        Guid oldId = Guid.NewGuid();
        Invitation oldInvitation = new()
        {
            Id = oldId,
            OrganizationId = OrgId,
            Token = Guid.NewGuid(),
            Email = "test@example.com",
            Role = "MEMBER",
            Status = "pending",
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };
        CreateInvitationCommand command = new("TEST@EXAMPLE.COM", "ADMIN");
        Invitation created = new() { Id = Guid.NewGuid(), Email = "TEST@EXAMPLE.COM", Role = "ADMIN", Status = "pending" };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationsByOrganizationIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([oldInvitation]);
        _mockInvitationRepo
            .Setup(r => r.UpdateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()))
            .Returns<Invitation, CancellationToken>((inv, _) => Task.FromResult(inv));
        _mockInvitationRepo
            .Setup(r => r.CreateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        Invitation result = await _service.CreateInvitationAsync(OrgId, command);

        result.Should().BeSameAs(created);
        _mockInvitationRepo.Verify(r => r.UpdateInvitationAsync(
            It.Is<Invitation>(i => i.Id == oldId && i.Status == "revoked"),
            It.IsAny<CancellationToken>()), Times.Once);
        _mockInvitationRepo.Verify(r => r.CreateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateInvitationAsync_WhenExistingInvitationIsNotPending_DoesNotRevoke()
    {
        Invitation acceptedInvitation = new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = OrgId,
            Email = "test@example.com",
            Status = "accepted"
        };
        CreateInvitationCommand command = new("test@example.com", "MEMBER");
        Invitation created = new() { Id = Guid.NewGuid(), Email = "test@example.com", Status = "pending" };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationsByOrganizationIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([acceptedInvitation]);
        _mockInvitationRepo
            .Setup(r => r.CreateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        await _service.CreateInvitationAsync(OrgId, command);

        _mockInvitationRepo.Verify(r => r.UpdateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ──────────────────────────────────────────────
    // 9–10. UpdateInvitationAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task UpdateInvitationAsync_WhenCommandNull_ThrowsArgumentNullException()
    {
        Func<Task> act = async () => await _service.UpdateInvitationAsync(Guid.NewGuid(), OrgId, null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task UpdateInvitationAsync_WhenInvitationNotFound_ThrowsInvalidOperationException()
    {
        Guid id = Guid.NewGuid();
        UpdateInvitationCommand command = new("ADMIN");

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invitation?)null);

        Func<Task> act = async () => await _service.UpdateInvitationAsync(id, OrgId, command);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Invitation not found");
    }

    [Fact]
    public async Task UpdateInvitationAsync_WhenValid_UpdatesRoleAndCommits()
    {
        Guid id = Guid.NewGuid();
        Invitation existing = new() { Id = id, OrganizationId = OrgId, Email = "a@b.com", Role = "MEMBER" };
        UpdateInvitationCommand command = new("ADMIN");

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _mockInvitationRepo
            .Setup(r => r.UpdateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()))
            .Returns<Invitation, CancellationToken>((inv, _) => Task.FromResult(inv));

        Invitation result = await _service.UpdateInvitationAsync(id, OrgId, command);

        result.Role.Should().Be("ADMIN");
        result.OrganizationId.Should().Be(OrgId);
        _mockInvitationRepo.Verify(r => r.UpdateInvitationAsync(
            It.Is<Invitation>(i => i.Role == "ADMIN"),
            It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ──────────────────────────────────────────────
    // 11. DeleteInvitationAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task DeleteInvitationAsync_DeletesAndCommits()
    {
        Guid id = Guid.NewGuid();

        await _service.DeleteInvitationAsync(id, OrgId);

        _mockInvitationRepo.Verify(r => r.DeleteInvitationAsync(id, OrgId, It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ──────────────────────────────────────────────
    // 12–15. ResendInvitationAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task ResendInvitationAsync_WhenInvitationNotFound_ThrowsInvalidOperationException()
    {
        Guid id = Guid.NewGuid();

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invitation?)null);

        Func<Task> act = async () => await _service.ResendInvitationAsync(id, OrgId, "Org", "admin@org.com", "Admin", "https://app.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Invitation not found");
    }

    [Fact]
    public async Task ResendInvitationAsync_WhenStatusAccepted_ThrowsInvalidOperationException()
    {
        Guid id = Guid.NewGuid();
        Invitation invitation = new() { Id = id, OrganizationId = OrgId, Email = "user@test.com", Status = "accepted" };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        Func<Task> act = async () => await _service.ResendInvitationAsync(id, OrgId, "Org", "admin@org.com", "Admin", "https://app.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Invitation already accepted");
    }

    [Fact]
    public async Task ResendInvitationAsync_WhenStatusRevoked_ThrowsInvalidOperationException()
    {
        Guid id = Guid.NewGuid();
        Invitation invitation = new() { Id = id, OrganizationId = OrgId, Email = "user@test.com", Status = "revoked" };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        Func<Task> act = async () => await _service.ResendInvitationAsync(id, OrgId, "Org", "admin@org.com", "Admin", "https://app.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Invitation was revoked");
    }

    [Fact]
    public async Task ResendInvitationAsync_WhenPending_SendsEmailAndUpdatesLastSentAt()
    {
        Guid id = Guid.NewGuid();
        Guid token = Guid.NewGuid();
        Invitation invitation = new()
        {
            Id = id,
            OrganizationId = OrgId,
            Token = token,
            Email = "user@test.com",
            Status = "pending",
            LastSentAt = DateTime.UtcNow.AddDays(-1)
        };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);
        _mockInvitationRepo
            .Setup(r => r.UpdateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()))
            .Returns<Invitation, CancellationToken>((inv, _) => Task.FromResult(inv));
        _mockEmailSender
            .Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _service.ResendInvitationAsync(id, OrgId, "My Org", "admin@org.com", "Admin User", "https://app.com");

        _mockEmailSender.Verify(e => e.SendEmailAsync(
            "user@test.com",
            "Organization invitation",
            It.Is<string>(html => html.Contains($"/invitations/request/{token}")),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Once);
        _mockInvitationRepo.Verify(r => r.UpdateInvitationAsync(
            It.Is<Invitation>(i => i.LastSentAt != null && i.UpdatedAt != default),
            It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ──────────────────────────────────────────────
    // 16–18. RevokeInvitationAsync
    // ──────────────────────────────────────────────

    [Fact]
    public async Task RevokeInvitationAsync_WhenInvitationNotFound_ThrowsInvalidOperationException()
    {
        Guid id = Guid.NewGuid();

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invitation?)null);

        Func<Task> act = async () => await _service.RevokeInvitationAsync(id, OrgId, "Org", "https://app.com");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Invitation not found");
    }

    [Fact]
    public async Task RevokeInvitationAsync_WhenPending_RevokesAndSendsEmail()
    {
        Guid id = Guid.NewGuid();
        Invitation invitation = new()
        {
            Id = id,
            OrganizationId = OrgId,
            Token = Guid.NewGuid(),
            Email = "user@test.com",
            Role = "MEMBER",
            Status = "pending",
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);
        _mockInvitationRepo
            .Setup(r => r.UpdateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()))
            .Returns<Invitation, CancellationToken>((inv, _) => Task.FromResult(inv));
        _mockEmailSender
            .Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _service.RevokeInvitationAsync(id, OrgId, "My Org", "https://app.com");

        _mockInvitationRepo.Verify(r => r.UpdateInvitationAsync(
            It.Is<Invitation>(i => i.Id == id && i.Status == "revoked"),
            It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockEmailSender.Verify(e => e.SendEmailAsync(
            "user@test.com",
            "Invitation revoked",
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RevokeInvitationAsync_WhenNotPending_RevokesButDoesNotSendEmail()
    {
        Guid id = Guid.NewGuid();
        Invitation invitation = new()
        {
            Id = id,
            OrganizationId = OrgId,
            Token = Guid.NewGuid(),
            Email = "user@test.com",
            Role = "MEMBER",
            Status = "accepted",
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };

        _mockInvitationRepo
            .Setup(r => r.GetInvitationByIdAsync(id, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);
        _mockInvitationRepo
            .Setup(r => r.UpdateInvitationAsync(It.IsAny<Invitation>(), It.IsAny<CancellationToken>()))
            .Returns<Invitation, CancellationToken>((inv, _) => Task.FromResult(inv));

        await _service.RevokeInvitationAsync(id, OrgId, "My Org", "https://app.com");

        _mockInvitationRepo.Verify(r => r.UpdateInvitationAsync(
            It.Is<Invitation>(i => i.Status == "revoked"),
            It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockEmailSender.Verify(e => e.SendEmailAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ──────────────────────────────────────────────
    // 19. AcceptInvitationAsync – delegation
    // ──────────────────────────────────────────────

    [Fact]
    public async Task AcceptInvitationAsync_DelegatesToInvitationAcceptanceService()
    {
        Guid invitationId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        string userEmail = "user@test.com";
        InvitationAccepted expected = new("my-org", Guid.NewGuid(), "MEMBER");

        _mockAcceptanceService
            .Setup(s => s.AcceptInvitationAsync(invitationId, userId, userEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        InvitationAccepted result = await _service.AcceptInvitationAsync(invitationId, userId, userEmail);

        result.Should().BeSameAs(expected);
        _mockAcceptanceService.Verify(s => s.AcceptInvitationAsync(invitationId, userId, userEmail, It.IsAny<CancellationToken>()), Times.Once);
    }
}
