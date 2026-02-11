using FluentAssertions;
using MyTemplaceX.API.Controllers;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Invitations.Queries.GetAcceptedInvitations;
using MyTemplaceX.Application.Services.Invitations;
using MyTemplaceX.Contracts.Requests.Invitations;
using MyTemplaceX.Contracts.Responses.Invitations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.API.Tests.Controllers;

public class InvitationsControllerTests
{
    private readonly Mock<IInvitationService> _mockInvitationService;
    private readonly Mock<IOrganizationRepository> _mockOrganizationRepository;
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<IUserContext> _mockUserContext;
    private readonly Mock<ILogger<InvitationsController>> _mockLogger;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly InvitationsController _controller;
    private readonly Guid _organizationId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    public InvitationsControllerTests()
    {
        _mockInvitationService = new Mock<IInvitationService>();
        _mockOrganizationRepository = new Mock<IOrganizationRepository>();
        _mockUserRepository = new Mock<IUserRepository>();
        _mockUserContext = new Mock<IUserContext>();
        _mockLogger = new Mock<ILogger<InvitationsController>>();
        _mockConfiguration = new Mock<IConfiguration>();

        _mockUserContext.Setup(c => c.OrganizationId).Returns(_organizationId);
        _mockUserContext.Setup(c => c.UserId).Returns(_userId);
        _mockUserContext.Setup(c => c.UserName).Returns("Test User");

        _controller = new InvitationsController(
            _mockInvitationService.Object,
            _mockOrganizationRepository.Object,
            _mockUserRepository.Object,
            _mockUserContext.Object,
            _mockLogger.Object,
            _mockConfiguration.Object);
    }

    #region GetInvitations

    [Fact]
    public async Task GetInvitations_ReturnsOkWithInvitations()
    {
        // Arrange
        List<Invitation> invitations = new()
        {
            new() { Id = Guid.NewGuid(), Email = "user1@example.com", Status = "pending" },
            new() { Id = Guid.NewGuid(), Email = "user2@example.com", Status = "pending" }
        };

        _mockInvitationService.Setup(s => s.GetInvitationsByOrganizationIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitations);

        // Act
        ActionResult<List<InvitationResponse>> result = await _controller.GetInvitations();

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        List<InvitationResponse> returnedInvitations = okResult.Value.Should().BeAssignableTo<List<InvitationResponse>>().Subject;
        returnedInvitations.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetInvitations_WhenExceptionThrown_ReturnsInternalServerError()
    {
        // Arrange
        _mockInvitationService.Setup(s => s.GetInvitationsByOrganizationIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        ActionResult<List<InvitationResponse>> result = await _controller.GetInvitations();

        // Assert
        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
    }

    #endregion

    #region GetInvitation

    [Fact]
    public async Task GetInvitation_WithValidId_ReturnsOk()
    {
        // Arrange
        Guid invitationId = Guid.NewGuid();
        Invitation invitation = new()
        {
            Id = invitationId,
            Email = "user@example.com",
            Status = "pending"
        };

        _mockInvitationService.Setup(s => s.GetInvitationByIdAsync(invitationId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);

        // Act
        ActionResult<InvitationResponse> result = await _controller.GetInvitation(invitationId);

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        InvitationResponse returnedInvitation = okResult.Value.Should().BeAssignableTo<InvitationResponse>().Subject;
        returnedInvitation.Email.Should().Be("user@example.com");
    }

    [Fact]
    public async Task GetInvitation_WithEmptyId_ReturnsBadRequest()
    {
        // Act
        ActionResult<InvitationResponse> result = await _controller.GetInvitation(Guid.Empty);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task GetInvitation_WithNotFound_ReturnsNotFound()
    {
        // Arrange
        Guid invitationId = Guid.NewGuid();

        _mockInvitationService.Setup(s => s.GetInvitationByIdAsync(invitationId, _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invitation?)null);

        // Act
        ActionResult<InvitationResponse> result = await _controller.GetInvitation(invitationId);

        // Assert
        NotFoundResult notFoundResult = result.Result.Should().BeOfType<NotFoundResult>().Subject;
    }

    [Fact]
    public async Task GetInvitation_WhenExceptionThrown_Returns500()
    {
        Guid invitationId = Guid.NewGuid();

        _mockInvitationService.Setup(s => s.GetInvitationByIdAsync(invitationId, _organizationId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<InvitationResponse> result = await _controller.GetInvitation(invitationId);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while retrieving the invitation");
    }

    #endregion

    #region GetInvitationByToken

    [Fact]
    public async Task GetInvitationByToken_WithValidToken_ReturnsOk()
    {
        Guid token = Guid.NewGuid();
        Invitation invitation = new()
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com",
            Status = "pending",
            Token = token,
            OrganizationId = _organizationId
        };

        _mockInvitationService.Setup(s => s.GetInvitationByTokenAsync(token, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitation);
        _mockOrganizationRepository.Setup(r => r.GetOrganizationByIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Organization { Id = _organizationId, Name = "Test Org" });

        ActionResult<InvitationResponse> result = await _controller.GetInvitationByToken(token);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        InvitationResponse returnedInvitation = okResult.Value.Should().BeAssignableTo<InvitationResponse>().Subject;
        returnedInvitation.Email.Should().Be("user@example.com");
    }

    [Fact]
    public async Task GetInvitationByToken_WithEmptyToken_ReturnsBadRequest()
    {
        ActionResult<InvitationResponse> result = await _controller.GetInvitationByToken(Guid.Empty);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("token is required");
    }

    [Fact]
    public async Task GetInvitationByToken_WhenNotFound_ReturnsNotFound()
    {
        Guid token = Guid.NewGuid();

        _mockInvitationService.Setup(s => s.GetInvitationByTokenAsync(token, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invitation?)null);

        ActionResult<InvitationResponse> result = await _controller.GetInvitationByToken(token);

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetInvitationByToken_WhenExceptionThrown_Returns500()
    {
        Guid token = Guid.NewGuid();

        _mockInvitationService.Setup(s => s.GetInvitationByTokenAsync(token, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<InvitationResponse> result = await _controller.GetInvitationByToken(token);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while retrieving the invitation");
    }

    #endregion

    #region CreateInvitation

    [Fact]
    public async Task CreateInvitation_WithValidRequest_ReturnsCreated()
    {
        // Arrange
        CreateInvitationRequest request = new()
        {
            Email = "newuser@example.com",
            Role = "member"
        };

        Invitation createdInvitation = new()
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            Role = request.Role,
            Status = "pending"
        };

        _mockInvitationService.Setup(s => s.CreateInvitationAsync(_organizationId, It.IsAny<Application.Invitations.Commands.CreateInvitation.CreateInvitationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdInvitation);

        // Act
        ActionResult<InvitationResponse> result = await _controller.CreateInvitation(request);

        // Assert
        CreatedAtActionResult createdAtResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        InvitationResponse returnedInvitation = createdAtResult.Value.Should().BeAssignableTo<InvitationResponse>().Subject;
        returnedInvitation.Email.Should().Be("newuser@example.com");
    }

    [Fact]
    public async Task CreateInvitation_WithNullRequest_ReturnsBadRequest()
    {
        // Act
        ActionResult<InvitationResponse> result = await _controller.CreateInvitation(null!);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task CreateInvitation_WithEmptyEmail_ReturnsBadRequest()
    {
        // Arrange
        CreateInvitationRequest request = new()
        {
            Email = string.Empty,
            Role = "member"
        };

        // Act
        ActionResult<InvitationResponse> result = await _controller.CreateInvitation(request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Email is required");
    }

    [Fact]
    public async Task CreateInvitation_WithWhitespaceEmail_ReturnsBadRequest()
    {
        CreateInvitationRequest request = new()
        {
            Email = "   ",
            Role = "member"
        };

        ActionResult<InvitationResponse> result = await _controller.CreateInvitation(request);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Email is required");
    }

    [Fact]
    public async Task CreateInvitation_WhenExceptionThrown_Returns500()
    {
        CreateInvitationRequest request = new() { Email = "new@example.com", Role = "member" };

        _mockInvitationService.Setup(s => s.CreateInvitationAsync(_organizationId, It.IsAny<Application.Invitations.Commands.CreateInvitation.CreateInvitationCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<InvitationResponse> result = await _controller.CreateInvitation(request);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while creating the invitation");
    }

    #endregion

    #region CheckCanInvite

    [Fact]
    public async Task CheckCanInvite_WhenCanInvite_ReturnsOkWithTrue()
    {
        CheckCanInviteRequest request = new() { Email = "user@example.com" };

        _mockInvitationService.Setup(s => s.CanInviteAsync("user@example.com", _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        ActionResult<CheckCanInviteResponse> result = await _controller.CheckCanInvite(request);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        CheckCanInviteResponse response = okResult.Value.Should().BeAssignableTo<CheckCanInviteResponse>().Subject;
        response.CanInvite.Should().BeTrue();
    }

    [Fact]
    public async Task CheckCanInvite_WhenCannotInvite_ReturnsOkWithFalse()
    {
        CheckCanInviteRequest request = new() { Email = "existing@example.com" };

        _mockInvitationService.Setup(s => s.CanInviteAsync("existing@example.com", _organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        ActionResult<CheckCanInviteResponse> result = await _controller.CheckCanInvite(request);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        CheckCanInviteResponse response = okResult.Value.Should().BeAssignableTo<CheckCanInviteResponse>().Subject;
        response.CanInvite.Should().BeFalse();
    }

    [Fact]
    public async Task CheckCanInvite_WithNullRequest_ReturnsBadRequest()
    {
        ActionResult<CheckCanInviteResponse> result = await _controller.CheckCanInvite(null!);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Email is required");
    }

    [Fact]
    public async Task CheckCanInvite_WithEmptyEmail_ReturnsBadRequest()
    {
        CheckCanInviteRequest request = new() { Email = string.Empty };

        ActionResult<CheckCanInviteResponse> result = await _controller.CheckCanInvite(request);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Email is required");
    }

    [Fact]
    public async Task CheckCanInvite_WithWhitespaceEmail_ReturnsBadRequest()
    {
        CheckCanInviteRequest request = new() { Email = "   " };

        ActionResult<CheckCanInviteResponse> result = await _controller.CheckCanInvite(request);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Email is required");
    }

    [Fact]
    public async Task CheckCanInvite_WhenExceptionThrown_Returns500()
    {
        CheckCanInviteRequest request = new() { Email = "user@example.com" };

        _mockInvitationService.Setup(s => s.CanInviteAsync(It.IsAny<string>(), _organizationId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<CheckCanInviteResponse> result = await _controller.CheckCanInvite(request);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while checking invitation eligibility");
    }

    #endregion

    #region UpdateInvitation

    [Fact]
    public async Task UpdateInvitation_WithValidRequest_ReturnsOk()
    {
        // Arrange
        Guid invitationId = Guid.NewGuid();
        UpdateInvitationRequest request = new()
        {
            Role = "admin"
        };

        Invitation updatedInvitation = new()
        {
            Id = invitationId,
            Email = "user@example.com",
            Role = "admin",
            Status = "pending"
        };

        _mockInvitationService.Setup(s => s.UpdateInvitationAsync(invitationId, _organizationId, It.IsAny<Application.Invitations.Commands.UpdateInvitation.UpdateInvitationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedInvitation);

        // Act
        ActionResult<InvitationResponse> result = await _controller.UpdateInvitation(invitationId, request);

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        InvitationResponse returnedInvitation = okResult.Value.Should().BeAssignableTo<InvitationResponse>().Subject;
        returnedInvitation.Role.Should().Be("admin");
    }

    [Fact]
    public async Task UpdateInvitation_WithEmptyId_ReturnsBadRequest()
    {
        // Arrange
        UpdateInvitationRequest request = new() { Role = "admin" };

        // Act
        ActionResult<InvitationResponse> result = await _controller.UpdateInvitation(Guid.Empty, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task UpdateInvitation_WithNullRequest_ReturnsBadRequest()
    {
        Guid invitationId = Guid.NewGuid();

        ActionResult<InvitationResponse> result = await _controller.UpdateInvitation(invitationId, null!);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task UpdateInvitation_WithNotFound_ReturnsNotFound()
    {
        // Arrange
        Guid invitationId = Guid.NewGuid();
        UpdateInvitationRequest request = new() { Role = "admin" };

        _mockInvitationService.Setup(s => s.UpdateInvitationAsync(invitationId, _organizationId, It.IsAny<Application.Invitations.Commands.UpdateInvitation.UpdateInvitationCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invitation not found"));

        // Act
        ActionResult<InvitationResponse> result = await _controller.UpdateInvitation(invitationId, request);

        // Assert
        NotFoundResult notFoundResult = result.Result.Should().BeOfType<NotFoundResult>().Subject;
    }

    [Fact]
    public async Task UpdateInvitation_WhenInvalidOperationExceptionNotNotFound_ReturnsBadRequest()
    {
        Guid invitationId = Guid.NewGuid();
        UpdateInvitationRequest request = new() { Role = "admin" };

        _mockInvitationService.Setup(s => s.UpdateInvitationAsync(invitationId, _organizationId, It.IsAny<Application.Invitations.Commands.UpdateInvitation.UpdateInvitationCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invalid role"));

        ActionResult<InvitationResponse> result = await _controller.UpdateInvitation(invitationId, request);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Invalid role");
    }

    [Fact]
    public async Task UpdateInvitation_WhenExceptionThrown_Returns500()
    {
        Guid invitationId = Guid.NewGuid();
        UpdateInvitationRequest request = new() { Role = "admin" };

        _mockInvitationService.Setup(s => s.UpdateInvitationAsync(invitationId, _organizationId, It.IsAny<Application.Invitations.Commands.UpdateInvitation.UpdateInvitationCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<InvitationResponse> result = await _controller.UpdateInvitation(invitationId, request);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while updating the invitation");
    }

    #endregion

    #region ResendInvitation

    [Fact]
    public async Task ResendInvitation_WithValidId_ReturnsOk()
    {
        Guid invitationId = Guid.NewGuid();
        _mockConfiguration.Setup(c => c["App:DashboardUrl"]).Returns("https://dashboard.example.com");
        _mockOrganizationRepository.Setup(r => r.GetOrganizationByIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Organization { Id = _organizationId, Name = "Test Org" });
        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = _userId, Email = "admin@example.com", Name = "Admin" });
        _mockInvitationService.Setup(s => s.ResendInvitationAsync(
                invitationId, _organizationId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        IActionResult result = await _controller.ResendInvitation(invitationId, null);

        OkObjectResult okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task ResendInvitation_WithEmptyId_ReturnsBadRequest()
    {
        IActionResult result = await _controller.ResendInvitation(Guid.Empty, null);

        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task ResendInvitation_WhenNotFound_ReturnsNotFound()
    {
        Guid invitationId = Guid.NewGuid();
        _mockConfiguration.Setup(c => c["App:DashboardUrl"]).Returns("https://dashboard.example.com");
        _mockOrganizationRepository.Setup(r => r.GetOrganizationByIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Organization { Id = _organizationId, Name = "Test Org" });
        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = _userId, Email = "admin@example.com" });
        _mockInvitationService.Setup(s => s.ResendInvitationAsync(
                It.IsAny<Guid>(), _organizationId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invitation not found"));

        IActionResult result = await _controller.ResendInvitation(invitationId, null);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task ResendInvitation_WhenInvalidOperationExceptionOther_ReturnsBadRequest()
    {
        Guid invitationId = Guid.NewGuid();
        _mockConfiguration.Setup(c => c["App:DashboardUrl"]).Returns("https://dashboard.example.com");
        _mockOrganizationRepository.Setup(r => r.GetOrganizationByIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Organization { Id = _organizationId, Name = "Test Org" });
        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = _userId, Email = "admin@example.com" });
        _mockInvitationService.Setup(s => s.ResendInvitationAsync(
                It.IsAny<Guid>(), _organizationId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invitation already accepted"));

        IActionResult result = await _controller.ResendInvitation(invitationId, null);

        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Invitation already accepted");
    }

    [Fact]
    public async Task ResendInvitation_WhenExceptionThrown_Returns500()
    {
        Guid invitationId = Guid.NewGuid();
        _mockConfiguration.Setup(c => c["App:DashboardUrl"]).Returns("https://dashboard.example.com");
        _mockOrganizationRepository.Setup(r => r.GetOrganizationByIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Organization { Id = _organizationId, Name = "Test Org" });
        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = _userId, Email = "admin@example.com" });
        _mockInvitationService.Setup(s => s.ResendInvitationAsync(
                It.IsAny<Guid>(), _organizationId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("SMTP error"));

        IActionResult result = await _controller.ResendInvitation(invitationId, null);

        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while resending the invitation");
    }

    [Fact]
    public async Task ResendInvitation_WithRequestBody_UsesProvidedOrganizationNameAndInvitedBy()
    {
        Guid invitationId = Guid.NewGuid();
        ResendInvitationRequest request = new()
        {
            OrganizationName = "Custom Org",
            InvitedByEmail = "custom@example.com",
            InvitedByName = "Custom Name"
        };
        _mockConfiguration.Setup(c => c["App:DashboardUrl"]).Returns("https://dashboard.example.com");
        _mockInvitationService.Setup(s => s.ResendInvitationAsync(
                invitationId, _organizationId, "Custom Org", "custom@example.com", "Custom Name", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        IActionResult result = await _controller.ResendInvitation(invitationId, request);

        result.Should().BeOfType<OkObjectResult>();
        _mockInvitationService.Verify(s => s.ResendInvitationAsync(
            invitationId, _organizationId, "Custom Org", "custom@example.com", "Custom Name", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region RevokeInvitation

    [Fact]
    public async Task RevokeInvitation_WithValidId_ReturnsOk()
    {
        Guid invitationId = Guid.NewGuid();
        _mockConfiguration.Setup(c => c["App:DashboardUrl"]).Returns("https://dashboard.example.com");
        _mockOrganizationRepository.Setup(r => r.GetOrganizationByIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Organization { Id = _organizationId, Name = "Test Org" });
        _mockInvitationService.Setup(s => s.RevokeInvitationAsync(
                invitationId, _organizationId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        IActionResult result = await _controller.RevokeInvitation(invitationId, new RevokeInvitationRequest() { OrganizationName = "Maestro" });

        OkObjectResult okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task RevokeInvitation_WithEmptyId_ReturnsBadRequest()
    {
        IActionResult result = await _controller.RevokeInvitation(Guid.Empty, null);

        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task RevokeInvitation_WhenNotFound_ReturnsNotFound()
    {
        Guid invitationId = Guid.NewGuid();
        _mockConfiguration.Setup(c => c["App:DashboardUrl"]).Returns("https://dashboard.example.com");
        _mockOrganizationRepository.Setup(r => r.GetOrganizationByIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Organization { Id = _organizationId, Name = "Test Org" });
        _mockInvitationService.Setup(s => s.RevokeInvitationAsync(
                It.IsAny<Guid>(), _organizationId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invitation not found"));

        IActionResult result = await _controller.RevokeInvitation(invitationId, null);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task RevokeInvitation_WhenInvalidOperationExceptionOther_ReturnsBadRequest()
    {
        Guid invitationId = Guid.NewGuid();
        _mockConfiguration.Setup(c => c["App:DashboardUrl"]).Returns("https://dashboard.example.com");
        _mockOrganizationRepository.Setup(r => r.GetOrganizationByIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Organization { Id = _organizationId, Name = "Test Org" });
        _mockInvitationService.Setup(s => s.RevokeInvitationAsync(
                It.IsAny<Guid>(), _organizationId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invitation already revoked"));

        IActionResult result = await _controller.RevokeInvitation(invitationId, null);

        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("Invitation already revoked");
    }

    [Fact]
    public async Task RevokeInvitation_WhenExceptionThrown_Returns500()
    {
        Guid invitationId = Guid.NewGuid();
        _mockConfiguration.Setup(c => c["App:DashboardUrl"]).Returns("https://dashboard.example.com");
        _mockOrganizationRepository.Setup(r => r.GetOrganizationByIdAsync(_organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Organization { Id = _organizationId, Name = "Test Org" });
        _mockInvitationService.Setup(s => s.RevokeInvitationAsync(
                It.IsAny<Guid>(), _organizationId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        IActionResult result = await _controller.RevokeInvitation(invitationId, null);

        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while revoking the invitation");
    }

    #endregion

    #region DeleteInvitation

    [Fact]
    public async Task DeleteInvitation_WithValidId_ReturnsNoContent()
    {
        // Arrange
        Guid invitationId = Guid.NewGuid();

        _mockInvitationService.Setup(s => s.DeleteInvitationAsync(invitationId, _organizationId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        IActionResult result = await _controller.DeleteInvitation(invitationId);

        // Assert
        NoContentResult noContentResult = result.Should().BeOfType<NoContentResult>().Subject;
        _mockInvitationService.Verify(s => s.DeleteInvitationAsync(invitationId, _organizationId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteInvitation_WithEmptyId_ReturnsBadRequest()
    {
        // Act
        IActionResult result = await _controller.DeleteInvitation(Guid.Empty);

        // Assert
        BadRequestObjectResult badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task DeleteInvitation_WhenExceptionThrown_Returns500()
    {
        Guid invitationId = Guid.NewGuid();

        _mockInvitationService.Setup(s => s.DeleteInvitationAsync(invitationId, _organizationId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        IActionResult result = await _controller.DeleteInvitation(invitationId);

        ObjectResult statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().Be("An error occurred while deleting the invitation");
    }

    #endregion

    #region AcceptInvitation

    [Fact]
    public async Task AcceptInvitation_WithValidRequest_ReturnsOk()
    {
        // Arrange
        Guid invitationId = Guid.NewGuid();
        AcceptInvitationRequest request = new()
        {
            Email = "user@example.com"
        };

        User user = new()
        {
            Id = _userId,
            Email = "user@example.com"
        };

        InvitationAccepted response = new(
            "test-org",
            _organizationId,
            "MEMBER"
        );

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationService.Setup(s => s.AcceptInvitationAsync(invitationId, _userId, "user@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        ActionResult<AcceptInvitationResponse> result = await _controller.AcceptInvitation(invitationId, request);

        // Assert
        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        AcceptInvitationResponse returnedResponse = okResult.Value.Should().BeAssignableTo<AcceptInvitationResponse>().Subject;
        returnedResponse.OrganizationSlug.Should().Be("test-org");
    }

    [Fact]
    public async Task AcceptInvitation_WithEmptyId_ReturnsBadRequest()
    {
        // Arrange
        AcceptInvitationRequest request = new() { Email = "user@example.com" };

        // Act
        ActionResult<AcceptInvitationResponse> result = await _controller.AcceptInvitation(Guid.Empty, request);

        // Assert
        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeEquivalentTo(new { error = "Invitation ID is required" });
    }

    [Fact]
    public async Task AcceptInvitation_WithInvalidOperationExceptionNotFound_ReturnsNotFound()
    {
        Guid invitationId = Guid.NewGuid();
        AcceptInvitationRequest request = new() { Email = "user@example.com" };

        User user = new() { Id = _userId, Email = "user@example.com" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationService.Setup(s => s.AcceptInvitationAsync(invitationId, _userId, "user@example.com", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invitation not found"));

        ActionResult<AcceptInvitationResponse> result = await _controller.AcceptInvitation(invitationId, request);

        result.Result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task AcceptInvitation_WhenRequestNull_UsesUserEmailFromContext()
    {
        Guid invitationId = Guid.NewGuid();
        User user = new() { Id = _userId, Email = "context@example.com" };
        InvitationAccepted response = new("org", _organizationId, "MEMBER");

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationService.Setup(s => s.AcceptInvitationAsync(invitationId, _userId, "context@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        ActionResult<AcceptInvitationResponse> result = await _controller.AcceptInvitation(invitationId, null);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeAssignableTo<AcceptInvitationResponse>().Subject.OrganizationSlug.Should().Be("org");
        _mockInvitationService.Verify(s => s.AcceptInvitationAsync(invitationId, _userId, "context@example.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AcceptInvitation_WhenNoEmailInRequestAndUserNull_ReturnsBadRequest()
    {
        Guid invitationId = Guid.NewGuid();

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        ActionResult<AcceptInvitationResponse> result = await _controller.AcceptInvitation(invitationId, null);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeEquivalentTo(new { error = "User email is required. Please sign out and sign in again." });
    }

    [Fact]
    public async Task AcceptInvitation_WhenNoEmailInRequestAndUserHasNoEmail_ReturnsBadRequest()
    {
        Guid invitationId = Guid.NewGuid();
        User user = new() { Id = _userId, Email = null! };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        ActionResult<AcceptInvitationResponse> result = await _controller.AcceptInvitation(invitationId, null);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeEquivalentTo(new { error = "User email is required. Please sign out and sign in again." });
    }

    [Fact]
    public async Task AcceptInvitation_WhenEmptyEmailInRequestAndUserHasNoEmail_ReturnsBadRequest()
    {
        Guid invitationId = Guid.NewGuid();
        AcceptInvitationRequest request = new() { Email = "" };
        User user = new() { Id = _userId, Email = "" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        ActionResult<AcceptInvitationResponse> result = await _controller.AcceptInvitation(invitationId, request);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeEquivalentTo(new { error = "User email is required. Please sign out and sign in again." });
    }

    [Fact]
    public async Task AcceptInvitation_WhenInvalidOperationExceptionNotNotFound_ReturnsBadRequest()
    {
        Guid invitationId = Guid.NewGuid();
        AcceptInvitationRequest request = new() { Email = "user@example.com" };
        User user = new() { Id = _userId, Email = "user@example.com" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationService.Setup(s => s.AcceptInvitationAsync(invitationId, _userId, "user@example.com", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invitation expired"));

        ActionResult<AcceptInvitationResponse> result = await _controller.AcceptInvitation(invitationId, request);

        BadRequestObjectResult badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeEquivalentTo(new { error = "Invitation expired" });
    }

    [Fact]
    public async Task AcceptInvitation_WhenExceptionThrown_Returns500()
    {
        Guid invitationId = Guid.NewGuid();
        AcceptInvitationRequest request = new() { Email = "user@example.com" };
        User user = new() { Id = _userId, Email = "user@example.com" };

        _mockUserRepository.Setup(r => r.GetUserByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _mockInvitationService.Setup(s => s.AcceptInvitationAsync(invitationId, _userId, "user@example.com", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<AcceptInvitationResponse> result = await _controller.AcceptInvitation(invitationId, request);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
        statusResult.Value.Should().BeEquivalentTo(new { error = "An error occurred while accepting the invitation" });
    }

    #endregion
}
