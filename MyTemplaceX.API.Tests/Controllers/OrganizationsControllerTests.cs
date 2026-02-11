using FluentAssertions;
using MyTemplaceX.API.Controllers;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Services.Organizations;
using MyTemplaceX.Contracts.Requests.Organizations;
using MyTemplaceX.Contracts.Responses.Organizations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.API.Tests.Controllers;

public class OrganizationsControllerTests
{
    private readonly Mock<IOrganizationService> _mockOrganizationService;
    private readonly Mock<IUserContext> _mockUserContext;
    private readonly Mock<IBlobStorageService> _mockBlobStorageService;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<ILogger<OrganizationsController>> _mockLogger;
    private readonly OrganizationsController _controller;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _organizationId = Guid.NewGuid();

    public OrganizationsControllerTests()
    {
        _mockOrganizationService = new Mock<IOrganizationService>();
        _mockUserContext = new Mock<IUserContext>();
        _mockBlobStorageService = new Mock<IBlobStorageService>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockLogger = new Mock<ILogger<OrganizationsController>>();

        _mockUserContext.Setup(c => c.UserId).Returns(_userId);

        _controller = new OrganizationsController(
            _mockOrganizationService.Object,
            _mockUserContext.Object,
            _mockBlobStorageService.Object,
            _mockConfiguration.Object,
            _mockLogger.Object);
    }

    private static Organization CreateOrganization(Guid id, string name = "Org", string slug = "org")
    {
        return new()
        {
            Id = id,
            Name = name,
            Slug = slug,
            Email = null,
            Phone = null,
            Address = null,
            Website = null,
            Logo = null
        };
    }

    #region GetOrganizations

    [Fact]
    public async Task GetOrganizations_ReturnsOkWithList()
    {
        var orgs = new List<Organization> { CreateOrganization(Guid.NewGuid(), "A", "a") };
        _mockOrganizationService.Setup(s => s.GetOrganizationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(orgs);
        _mockBlobStorageService.Setup(b => b.GetReadOnlySasUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        ActionResult<List<OrganizationResponse>> result = await _controller.GetOrganizations();

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeAssignableTo<List<OrganizationResponse>>().Subject.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetOrganizations_WhenExceptionThrown_ReturnsInternalServerError()
    {
        _mockOrganizationService.Setup(s => s.GetOrganizationsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<List<OrganizationResponse>> result = await _controller.GetOrganizations();

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
    }

    #endregion

    #region GetMyOrganizations

    [Fact]
    public async Task GetMyOrganizations_ReturnsOkWithList()
    {
        var orgs = new List<Organization> { CreateOrganization(_organizationId) };
        _mockOrganizationService.Setup(s => s.GetUserOrganizationsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(orgs);

        ActionResult<List<OrganizationResponse>> result = await _controller.GetMyOrganizations();

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeAssignableTo<List<OrganizationResponse>>().Subject.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetMyOrganizations_WhenExceptionThrown_ReturnsInternalServerError()
    {
        _mockOrganizationService.Setup(s => s.GetUserOrganizationsAsync(_userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<List<OrganizationResponse>> result = await _controller.GetMyOrganizations();

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
    }

    #endregion

    #region GetOrganization

    [Fact]
    public async Task GetOrganization_WhenIdEmpty_ReturnsBadRequest()
    {
        ActionResult<OrganizationResponse> result = await _controller.GetOrganization(Guid.Empty);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task GetOrganization_WhenNoAccess_ReturnsForbid()
    {
        Guid id = Guid.NewGuid();
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        ActionResult<OrganizationResponse> result = await _controller.GetOrganization(id);

        result.Result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task GetOrganization_WhenExistsAndHasAccess_ReturnsOk()
    {
        Guid id = Guid.NewGuid();
        var org = CreateOrganization(id);
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockOrganizationService.Setup(s => s.GetOrganizationByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);

        ActionResult<OrganizationResponse> result = await _controller.GetOrganization(id);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeAssignableTo<OrganizationResponse>().Subject;
        response.Id.Should().Be(id);
        response.Name.Should().Be(org.Name);
    }

    [Fact]
    public async Task GetOrganization_WhenNotFound_ReturnsNotFound()
    {
        Guid id = Guid.NewGuid();
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockOrganizationService.Setup(s => s.GetOrganizationByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Organization?)null);

        ActionResult<OrganizationResponse> result = await _controller.GetOrganization(id);

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region GetOrganizationDetails

    [Fact]
    public async Task GetOrganizationDetails_WhenIdEmpty_ReturnsBadRequest()
    {
        ActionResult<OrganizationDetailsResponse> result = await _controller.GetOrganizationDetails(Guid.Empty);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task GetOrganizationDetails_WhenNoAccess_ReturnsForbid()
    {
        Guid id = Guid.NewGuid();
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        ActionResult<OrganizationDetailsResponse> result = await _controller.GetOrganizationDetails(id);

        result.Result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task GetOrganizationDetails_WhenExists_ReturnsOk()
    {
        Guid id = Guid.NewGuid();
        var org = CreateOrganization(id);
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockOrganizationService.Setup(s => s.GetOrganizationDetailsAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);

        ActionResult<OrganizationDetailsResponse> result = await _controller.GetOrganizationDetails(id);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeAssignableTo<OrganizationDetailsResponse>();
    }

    #endregion

    #region CreateOrganization

    [Fact]
    public async Task CreateOrganization_WithNullRequest_ReturnsBadRequest()
    {
        ActionResult<OrganizationResponse> result = await _controller.CreateOrganization(null!);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task CreateOrganization_WithEmptyName_ReturnsBadRequest()
    {
        var request = new CreateOrganizationRequest { Name = "", Slug = "slug" };

        ActionResult<OrganizationResponse> result = await _controller.CreateOrganization(request);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Name is required");
    }

    [Fact]
    public async Task CreateOrganization_WithEmptySlug_ReturnsBadRequest()
    {
        var request = new CreateOrganizationRequest { Name = "Org", Slug = "   " };

        ActionResult<OrganizationResponse> result = await _controller.CreateOrganization(request);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Slug is required");
    }

    [Fact]
    public async Task CreateOrganization_WhenSlugTaken_ReturnsBadRequest()
    {
        var request = new CreateOrganizationRequest { Name = "Org", Slug = "taken" };
        _mockOrganizationService.Setup(s => s.SlugIsAvailableAsync("taken", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        ActionResult<OrganizationResponse> result = await _controller.CreateOrganization(request);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Slug is already taken");
    }

    [Fact]
    public async Task CreateOrganization_WithValidRequest_ReturnsCreated()
    {
        var request = new CreateOrganizationRequest { Name = "New Org", Slug = "new-org" };
        var org = CreateOrganization(Guid.NewGuid(), request.Name, request.Slug);
        _mockOrganizationService.Setup(s => s.SlugIsAvailableAsync("new-org", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockOrganizationService.Setup(s => s.CreateOrganizationAsync(It.IsAny<Application.Organizations.Commands.CreateOrganization.CreateOrganizationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);

        ActionResult<OrganizationResponse> result = await _controller.CreateOrganization(request);

        CreatedAtActionResult createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.ActionName.Should().Be(nameof(OrganizationsController.GetOrganization));
        createdResult.RouteValues!["id"].Should().Be(org.Id);
    }

    #endregion

    #region UpdateOrganization

    [Fact]
    public async Task UpdateOrganization_WhenIdEmpty_ReturnsBadRequest()
    {
        var request = new UpdateOrganizationRequest { Name = "Updated" };

        ActionResult<OrganizationResponse> result = await _controller.UpdateOrganization(Guid.Empty, request);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task UpdateOrganization_WithNullRequest_ReturnsBadRequest()
    {
        ActionResult<OrganizationResponse> result = await _controller.UpdateOrganization(Guid.NewGuid(), null!);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task UpdateOrganization_WhenNoAccess_ReturnsForbid()
    {
        Guid id = Guid.NewGuid();
        var request = new UpdateOrganizationRequest { Name = "Updated" };
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        ActionResult<OrganizationResponse> result = await _controller.UpdateOrganization(id, request);

        result.Result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task UpdateOrganization_WhenNotFound_ReturnsNotFound()
    {
        Guid id = Guid.NewGuid();
        var request = new UpdateOrganizationRequest { Name = "Updated" };
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockOrganizationService.Setup(s => s.UpdateOrganizationAsync(id, It.IsAny<Application.Organizations.Commands.UpdateOrganization.UpdateOrganizationCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Organization not found"));

        ActionResult<OrganizationResponse> result = await _controller.UpdateOrganization(id, request);

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region UpdateOrganizationSlug

    [Fact]
    public async Task UpdateOrganizationSlug_WhenIdEmpty_ReturnsBadRequest()
    {
        var request = new UpdateOrganizationSlugRequest { Slug = "new-slug" };

        ActionResult<OrganizationResponse> result = await _controller.UpdateOrganizationSlug(Guid.Empty, request);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task UpdateOrganizationSlug_WithNullRequest_ReturnsBadRequest()
    {
        ActionResult<OrganizationResponse> result = await _controller.UpdateOrganizationSlug(Guid.NewGuid(), null!);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Slug is required");
    }

    [Fact]
    public async Task UpdateOrganizationSlug_WhenSlugTaken_ReturnsBadRequest()
    {
        Guid id = Guid.NewGuid();
        var request = new UpdateOrganizationSlugRequest { Slug = "taken" };
        _mockOrganizationService.Setup(s => s.SlugIsAvailableAsync("taken", id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        ActionResult<OrganizationResponse> result = await _controller.UpdateOrganizationSlug(id, request);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Slug is already taken");
    }

    #endregion

    #region CheckSlug

    [Fact]
    public async Task CheckSlug_WhenSlugEmpty_ReturnsBadRequest()
    {
        ActionResult<CheckSlugResponse> result = await _controller.CheckSlug("  ", null);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("slug is required");
    }

    [Fact]
    public async Task CheckSlug_WhenAvailable_ReturnsOkWithTrue()
    {
        _mockOrganizationService.Setup(s => s.SlugIsAvailableAsync("my-slug", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        ActionResult<CheckSlugResponse> result = await _controller.CheckSlug("my-slug", null);

        OkObjectResult okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeAssignableTo<CheckSlugResponse>().Subject;
        response.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public async Task CheckSlug_WhenExceptionThrown_ReturnsInternalServerError()
    {
        _mockOrganizationService.Setup(s => s.SlugIsAvailableAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        ActionResult<CheckSlugResponse> result = await _controller.CheckSlug("slug", null);

        ObjectResult statusResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(500);
    }

    #endregion

    #region GetOrganizationLogo

    [Fact]
    public async Task GetOrganizationLogo_WhenIdEmpty_ReturnsBadRequest()
    {
        ActionResult<string?> result = await _controller.GetOrganizationLogo(Guid.Empty);

        BadRequestObjectResult badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task GetOrganizationLogo_WhenNoAccess_ReturnsForbid()
    {
        Guid id = Guid.NewGuid();
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        ActionResult<string?> result = await _controller.GetOrganizationLogo(id);

        result.Result.Should().BeOfType<ForbidResult>();
    }

    #endregion

    #region DeleteOrganization

    [Fact]
    public async Task DeleteOrganization_WhenIdEmpty_ReturnsBadRequest()
    {
        IActionResult result = await _controller.DeleteOrganization(Guid.Empty);

        BadRequestObjectResult badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("id is required");
    }

    [Fact]
    public async Task DeleteOrganization_WhenNoAccess_ReturnsForbid()
    {
        Guid id = Guid.NewGuid();
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        IActionResult result = await _controller.DeleteOrganization(id);

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task DeleteOrganization_WhenSuccess_ReturnsNoContent()
    {
        Guid id = Guid.NewGuid();
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockOrganizationService.Setup(s => s.DeleteOrganizationAsync(id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        IActionResult result = await _controller.DeleteOrganization(id);

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task DeleteOrganization_WhenNotFound_ReturnsNotFound()
    {
        Guid id = Guid.NewGuid();
        _mockOrganizationService.Setup(s => s.IsUserMemberOfOrganizationAsync(_userId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockOrganizationService.Setup(s => s.DeleteOrganizationAsync(id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Organization not found"));

        IActionResult result = await _controller.DeleteOrganization(id);

        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion
}
