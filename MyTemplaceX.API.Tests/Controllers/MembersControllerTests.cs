using FluentAssertions;
using MyTemplaceX.API.Controllers;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember;
using MyTemplaceX.Contracts.Requests.Members;
using MyTemplaceX.Contracts.Responses.Members;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.API.Tests.Controllers;

public class MembersControllerTests
{
    private readonly Mock<IMembershipRepository> _mockMembershipRepository;
    private readonly Mock<IUserContext> _mockUserContext;
    private readonly Mock<IBlobStorageService> _blob;
    private readonly Mock<ILogger<MembersController>> _mockLogger;
    private readonly MembersController _controller;
    private readonly Guid _organizationId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    public MembersControllerTests()
    {
        _mockMembershipRepository = new Mock<IMembershipRepository>();
        _mockUserContext = new Mock<IUserContext>();
        _blob = new Mock<IBlobStorageService>();
        _mockLogger = new Mock<ILogger<MembersController>>();

        _mockUserContext.Setup(c => c.UserId).Returns(_userId);

        _controller = new MembersController(
            _mockMembershipRepository.Object,
            _mockUserContext.Object,
            _blob.Object,
            _mockLogger.Object);
    }

    #region GetMembers

    [Fact]
    public async Task GetMembers_WithValidOrganizationId_ReturnsOk()
    {
        // Arrange
        List<MemberUser> members =
        [
            new(Guid.NewGuid(), null, "User 1", "user1@example.com", "member", false, DateTime.UtcNow, null),
            new(Guid.NewGuid(), null, "User 2", "user2@example.com", "member", false, DateTime.UtcNow, null)
        ];

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetOrganizationMembersAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(members);

        // Act
        ActionResult<List<MemberResponse>> result = await _controller.GetMembers(_organizationId);

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        List<MemberResponse> returnedMembers = okResult.Value.Should().BeAssignableTo<List<MemberResponse>>().Subject;
        returnedMembers.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetMembers_WithEmptyOrganizationId_ReturnsBadRequest()
    {
        // Act
        ActionResult<List<MemberResponse>> result = await _controller.GetMembers(Guid.Empty);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("organizationId is required");
    }

    [Fact]
    public async Task GetMembers_WhenUserNotMember_ReturnsForbid()
    {
        // Arrange
        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        ActionResult<List<MemberResponse>> result = await _controller.GetMembers(_organizationId);

        // Assert
        ForbidResult forbidResult = result.Result.Should().BeOfType<ForbidResult>().Subject;
    }

    [Fact]
    public async Task GetMembers_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetOrganizationMembersAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult<List<MemberResponse>> result = await _controller.GetMembers(_organizationId);

        // Assert
        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
    }

    #endregion

    #region ChangeRole

    [Fact]
    public async Task ChangeRole_WithValidRequest_ReturnsOk()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        ChangeRoleRequest request = new()
        {
            Role = "admin"
        };

        Membership membership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "member",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);
        _mockMembershipRepository.Setup(r => r.UpdateMembershipRoleAsync(targetUserId, _organizationId, "admin", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, targetUserId, request);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockMembershipRepository.Verify(r => r.UpdateMembershipRoleAsync(targetUserId, _organizationId, "admin", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangeRole_WithEmptyOrganizationId_ReturnsBadRequest()
    {
        // Arrange
        ChangeRoleRequest request = new() { Role = "admin" };

        // Act
        ActionResult result = await _controller.ChangeRole(Guid.Empty, Guid.NewGuid(), request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("organizationId is required");
    }

    [Fact]
    public async Task ChangeRole_WithEmptyUserId_ReturnsBadRequest()
    {
        // Arrange
        ChangeRoleRequest request = new() { Role = "admin" };

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, Guid.Empty, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("userId is required");
    }

    [Fact]
    public async Task ChangeRole_WithNullRequest_ReturnsBadRequest()
    {
        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, Guid.NewGuid(), null!);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Role is required");
    }

    [Fact]
    public async Task ChangeRole_WithEmptyRole_ReturnsBadRequest()
    {
        // Arrange
        ChangeRoleRequest request = new() { Role = string.Empty };

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, Guid.NewGuid(), request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Role is required");
    }

    [Fact]
    public async Task ChangeRole_WithWhitespaceRole_ReturnsBadRequest()
    {
        // Arrange
        ChangeRoleRequest request = new() { Role = "   " };

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, Guid.NewGuid(), request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Role is required");
    }

    [Fact]
    public async Task ChangeRole_WhenUserNotMember_ReturnsForbid()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        ChangeRoleRequest request = new() { Role = "admin" };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, targetUserId, request);

        // Assert
        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task ChangeRole_WhenSettingSuperAdminWithPermission_ReturnsOk()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        ChangeRoleRequest request = new() { Role = "superAdmin" };

        Membership membership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "member",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);
        _mockMembershipRepository.Setup(r => r.IsSuperAdminAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.UpdateMembershipRoleAsync(targetUserId, _organizationId, "superAdmin", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, targetUserId, request);

        // Assert
        result.Should().BeOfType<OkResult>();
        _mockMembershipRepository.Verify(r => r.UpdateMembershipRoleAsync(targetUserId, _organizationId, "superAdmin", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangeRole_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        ChangeRoleRequest request = new() { Role = "admin" };

        Membership membership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "member",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);
        _mockMembershipRepository.Setup(r => r.UpdateMembershipRoleAsync(targetUserId, _organizationId, "admin", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, targetUserId, request);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task ChangeRole_WhenMembershipNotFound_ReturnsNotFound()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        ChangeRoleRequest request = new() { Role = "admin" };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Membership?)null);

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, targetUserId, request);

        // Assert
        NotFoundObjectResult notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.Value.Should().Be("Membership not found");
    }

    [Fact]
    public async Task ChangeRole_WhenTargetIsOwner_ReturnsBadRequest()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        ChangeRoleRequest request = new() { Role = "admin" };

        Membership membership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "admin",
            IsOwner = true
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, targetUserId, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Owners have to be admin");
    }

    [Fact]
    public async Task ChangeRole_WhenSettingSuperAdminWithoutPermission_ReturnsForbid()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        ChangeRoleRequest request = new() { Role = "superAdmin" };

        Membership membership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "member",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);
        _mockMembershipRepository.Setup(r => r.IsSuperAdminAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        ActionResult result = await _controller.ChangeRole(_organizationId, targetUserId, request);

        // Assert
        ForbidResult forbidResult = result.Should().BeOfType<ForbidResult>().Subject;
    }

    #endregion

    #region RemoveMember

    [Fact]
    public async Task RemoveMember_WithEmptyOrganizationId_ReturnsBadRequest()
    {
        // Act
        ActionResult result = await _controller.RemoveMember(Guid.Empty, Guid.NewGuid());

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("organizationId is required");
    }

    [Fact]
    public async Task RemoveMember_WithEmptyUserId_ReturnsBadRequest()
    {
        // Act
        ActionResult result = await _controller.RemoveMember(_organizationId, Guid.Empty);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("userId is required");
    }

    [Fact]
    public async Task RemoveMember_WhenUserNotMember_ReturnsForbid()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        ActionResult result = await _controller.RemoveMember(_organizationId, targetUserId);

        // Assert
        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task RemoveMember_WhenMembershipNotFound_ReturnsNotFound()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.IsAdminAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Membership?)null);

        // Act
        ActionResult result = await _controller.RemoveMember(_organizationId, targetUserId);

        // Assert
        NotFoundObjectResult notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.Value.Should().Be("Membership not found");
    }

    [Fact]
    public async Task RemoveMember_WhenNotAdminOrSuperAdminRemovingOther_ReturnsForbid()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();

        Membership membership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "member",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.IsAdminAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository.Setup(r => r.IsSuperAdminAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        ActionResult result = await _controller.RemoveMember(_organizationId, targetUserId);

        // Assert
        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task RemoveMember_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();

        Membership membership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "member",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.IsAdminAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);
        _mockMembershipRepository.Setup(r => r.DeleteMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.RemoveMember(_organizationId, targetUserId);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task RemoveMember_WithValidRequest_ReturnsOk()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();

        Membership membership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "member",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.IsAdminAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);
        _mockMembershipRepository.Setup(r => r.DeleteMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.RemoveMember(_organizationId, targetUserId);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockMembershipRepository.Verify(r => r.DeleteMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveMember_WhenRemovingSelf_ReturnsOk()
    {
        // Arrange
        Membership membership = new()
        {
            UserId = _userId,
            OrganizationId = _organizationId,
            Role = "member",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);
        _mockMembershipRepository.Setup(r => r.DeleteMembershipAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.RemoveMember(_organizationId, _userId);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
    }

    [Fact]
    public async Task RemoveMember_WhenTargetIsOwner_ReturnsBadRequest()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();

        Membership membership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "admin",
            IsOwner = true
        };

        _mockMembershipRepository.Setup(r => r.IsUserMemberOfOrganizationAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.IsAdminAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);

        // Act
        ActionResult result = await _controller.RemoveMember(_organizationId, targetUserId);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Owners cannot be removed");
    }

    #endregion

    #region TransferOwnership

    [Fact]
    public async Task TransferOwnership_WithEmptyOrganizationId_ReturnsBadRequest()
    {
        // Arrange
        TransferOwnershipRequest request = new() { TargetId = Guid.NewGuid() };

        // Act
        ActionResult result = await _controller.TransferOwnership(Guid.Empty, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("organizationId is required");
    }

    [Fact]
    public async Task TransferOwnership_WhenNullRequest_ReturnsBadRequest()
    {
        // Act
        ActionResult result = await _controller.TransferOwnership(_organizationId, null!);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Target user ID is required");
    }

    [Fact]
    public async Task TransferOwnership_WhenTargetIdEmpty_ReturnsBadRequest()
    {
        // Arrange
        TransferOwnershipRequest request = new() { TargetId = Guid.Empty };

        // Act
        ActionResult result = await _controller.TransferOwnership(_organizationId, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Target user ID is required");
    }

    [Fact]
    public async Task TransferOwnership_WhenTargetNotMember_ReturnsNotFound()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        TransferOwnershipRequest request = new() { TargetId = targetUserId };

        _mockMembershipRepository.Setup(r => r.IsOwnerAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.IsAdminAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Membership?)null);

        // Act
        ActionResult result = await _controller.TransferOwnership(_organizationId, request);

        // Assert
        NotFoundObjectResult notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.Value.Should().Be("Target user is not a member of this organization");
    }

    [Fact]
    public async Task TransferOwnership_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        TransferOwnershipRequest request = new() { TargetId = targetUserId };

        Membership targetMembership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "admin",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsOwnerAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.IsAdminAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetMembership);
        _mockMembershipRepository.Setup(r => r.UpdateOwnershipAsync(_userId, targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult result = await _controller.TransferOwnership(_organizationId, request);

        // Assert
        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task TransferOwnership_WithValidRequest_ReturnsOk()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        TransferOwnershipRequest request = new()
        {
            TargetId = targetUserId
        };

        Membership targetMembership = new()
        {
            UserId = targetUserId,
            OrganizationId = _organizationId,
            Role = "admin",
            IsOwner = false
        };

        _mockMembershipRepository.Setup(r => r.IsOwnerAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.IsAdminAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.GetMembershipAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetMembership);
        _mockMembershipRepository.Setup(r => r.UpdateOwnershipAsync(_userId, targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        ActionResult result = await _controller.TransferOwnership(_organizationId, request);

        // Assert
        OkResult okResult = result.Should().BeOfType<OkResult>().Subject;
        _mockMembershipRepository.Verify(r => r.UpdateOwnershipAsync(_userId, targetUserId, _organizationId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TransferOwnership_WhenTransferringToSelf_ReturnsBadRequest()
    {
        // Arrange
        TransferOwnershipRequest request = new()
        {
            TargetId = _userId
        };

        // Act
        ActionResult result = await _controller.TransferOwnership(_organizationId, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("You can't transfer ownership to yourself");
    }

    [Fact]
    public async Task TransferOwnership_WhenNotOwner_ReturnsForbid()
    {
        // Arrange
        TransferOwnershipRequest request = new()
        {
            TargetId = Guid.NewGuid()
        };

        _mockMembershipRepository.Setup(r => r.IsOwnerAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        ActionResult result = await _controller.TransferOwnership(_organizationId, request);

        // Assert
        ForbidResult forbidResult = result.Should().BeOfType<ForbidResult>().Subject;
    }

    [Fact]
    public async Task TransferOwnership_WhenTargetNotAdmin_ReturnsBadRequest()
    {
        // Arrange
        Guid targetUserId = Guid.NewGuid();
        TransferOwnershipRequest request = new()
        {
            TargetId = targetUserId
        };

        _mockMembershipRepository.Setup(r => r.IsOwnerAsync(_userId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockMembershipRepository.Setup(r => r.IsAdminAsync(targetUserId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        ActionResult result = await _controller.TransferOwnership(_organizationId, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Only admins can become owners");
    }

    #endregion
}
