using FluentAssertions;
using MyTemplaceX.API.Attributes;
using MyTemplaceX.API.Middleware;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.API.Tests.Middleware;

public class AuthorizationMiddlewareTests
{
    private readonly Mock<ILogger<AuthorizationMiddleware>> _loggerMock;
    private readonly Mock<RequestDelegate> _nextMock;
    private readonly Mock<IMembershipRepository> _membershipRepositoryMock;
    private readonly IAuthorizationChecker _authorizationService;
    private readonly AuthorizationMiddleware _middleware;

    public AuthorizationMiddlewareTests()
    {
        _loggerMock = new Mock<ILogger<AuthorizationMiddleware>>();
        _nextMock = new Mock<RequestDelegate>();
        _membershipRepositoryMock = new Mock<IMembershipRepository>();
        _authorizationService = new AuthorizationChecker(_membershipRepositoryMock.Object);
        _middleware = new AuthorizationMiddleware(_nextMock.Object, _loggerMock.Object);
    }

    #region Null context

    [Fact]
    public async Task InvokeAsync_WhenContextIsNull_ThrowsArgumentNullException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => _middleware.InvokeAsync(null!, _authorizationService));
    }

    #endregion

    #region Skip authorization — health endpoint

    [Fact]
    public async Task InvokeAsync_HealthEndpoint_SkipsAuthorization()
    {
        // Arrange
        DefaultHttpContext context = CreateContext(path: "/health");

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_HealthEndpointCaseInsensitive_SkipsAuthorization()
    {
        // Arrange
        DefaultHttpContext context = CreateContext(path: "/Health");

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    #endregion

    #region Skip authorization — public auth routes

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/register")]
    [InlineData("/api/auth/logout")]
    [InlineData("/api/auth/forgot-password")]
    [InlineData("/api/auth/reset-password")]
    [InlineData("/api/auth/verify-email")]
    [InlineData("/api/auth/resend-verification")]
    [InlineData("/api/auth/change-email")]
    public async Task InvokeAsync_PublicAuthRoute_SkipsAuthorization(string path)
    {
        // Arrange
        DefaultHttpContext context = CreateContext(path: path);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Theory]
    [InlineData("/api/auth/LOGIN")]
    [InlineData("/api/Auth/Register")]
    [InlineData("/API/AUTH/LOGOUT")]
    public async Task InvokeAsync_PublicAuthRouteCaseInsensitive_SkipsAuthorization(string path)
    {
        // Arrange
        DefaultHttpContext context = CreateContext(path: path);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_NonPublicAuthRoute_DoesNotSkip()
    {
        // Arrange — /api/auth/some-other is NOT in the public list
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/auth/some-other");
        SetUserContext(context, userId, orgId);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert — should still call next (no endpoint → no requirement → authorized)
        _nextMock.Verify(n => n(context), Times.Once);
    }

    #endregion

    #region Missing user context

    [Fact]
    public async Task InvokeAsync_MissingUserId_CallsNextWithoutAuthorization()
    {
        // Arrange — No UserId in context items
        DefaultHttpContext context = CreateContext(path: "/api/test");
        context.Items["OrganizationId"] = Guid.NewGuid();

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_MissingOrganizationId_CallsNextWithoutAuthorization()
    {
        // Arrange — No OrganizationId in context items
        DefaultHttpContext context = CreateContext(path: "/api/test");
        context.Items["UserId"] = Guid.NewGuid();

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_MissingBothUserIdAndOrganizationId_CallsNextWithoutAuthorization()
    {
        // Arrange
        DefaultHttpContext context = CreateContext(path: "/api/test");

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    #endregion

    #region No endpoint / no attribute — authorized by default

    [Fact]
    public async Task InvokeAsync_NoEndpoint_CallsNext()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/test");
        SetUserContext(context, userId, orgId);
        // No endpoint set → no requirement

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_EndpointWithNoAuthAttribute_CallsNext()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/test");
        SetUserContext(context, userId, orgId);
        SetEndpoint(context); // no attributes

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    #endregion

    #region RequireSuperAdmin

    [Fact]
    public async Task InvokeAsync_RequireSuperAdmin_WhenIsSuperAdminInContext_Authorized()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/admin/settings");
        SetUserContext(context, userId, orgId, isSuperAdmin: true);
        SetEndpoint(context, new RequireSuperAdminAttribute());

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireSuperAdmin_WhenNotInContextButRepoReturnsTrue_Authorized()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/admin/settings");
        SetUserContext(context, userId, orgId, isSuperAdmin: false);
        SetEndpoint(context, new RequireSuperAdminAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireSuperAdmin_WhenNotSuperAdmin_ReturnsForbidden()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/admin/settings");
        SetUserContext(context, userId, orgId, isSuperAdmin: false);
        SetEndpoint(context, new RequireSuperAdminAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
        context.Response.StatusCode.Should().Be(403);
        string body = await ReadResponseBodyAsync(context);
        body.Should().Contain("Super Admin access required");
    }

    [Fact]
    public async Task InvokeAsync_RequireSuperAdmin_WhenIsSuperAdminInContext_DoesNotCallRepository()
    {
        // Arrange — short-circuit: no repo call needed when IsSuperAdmin flag is true
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/admin/settings");
        SetUserContext(context, userId, orgId, isSuperAdmin: true);
        SetEndpoint(context, new RequireSuperAdminAttribute());

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _membershipRepositoryMock.Verify(
            r => r.IsSuperAdminAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    #region RequireAdmin

    [Fact]
    public async Task InvokeAsync_RequireAdmin_WhenUserIsAdmin_Authorized()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/organizations/settings");
        SetUserContext(context, userId, orgId);
        SetEndpoint(context, new RequireAdminAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _membershipRepositoryMock
            .Setup(r => r.IsAdminAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireAdmin_WhenUserIsSuperAdmin_Authorized()
    {
        // Arrange — super admin should pass admin check too
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/organizations/settings");
        SetUserContext(context, userId, orgId);
        SetEndpoint(context, new RequireAdminAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireAdmin_WhenUserIsNotAdmin_ReturnsForbidden()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/organizations/settings");
        SetUserContext(context, userId, orgId);
        SetEndpoint(context, new RequireAdminAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _membershipRepositoryMock
            .Setup(r => r.IsAdminAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
        context.Response.StatusCode.Should().Be(403);
        string body = await ReadResponseBodyAsync(context);
        body.Should().Contain("Admin access required");
    }

    #endregion

    #region RequireMember

    [Fact]
    public async Task InvokeAsync_RequireMember_WhenUserIsMember_Authorized()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/workflows");
        SetUserContext(context, userId, orgId);
        SetEndpoint(context, new RequireMemberAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireMember_WhenUserIsSuperAdmin_Authorized()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/workflows");
        SetUserContext(context, userId, orgId);
        SetEndpoint(context, new RequireMemberAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireMember_WhenUserIsNotMember_ReturnsForbidden()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/workflows");
        SetUserContext(context, userId, orgId);
        SetEndpoint(context, new RequireMemberAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
        context.Response.StatusCode.Should().Be(403);
        string body = await ReadResponseBodyAsync(context);
        body.Should().Contain("Member access required");
    }

    #endregion

    #region User-only endpoints with empty OrganizationId

    [Fact]
    public async Task InvokeAsync_RequireMember_MyOrganizations_WithEmptyOrgId_Authorized()
    {
        // Arrange — user just accepted invite, OrganizationId = Guid.Empty
        Guid userId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/organizations/my-organizations", method: "GET");
        SetUserContext(context, userId, Guid.Empty);
        SetEndpoint(context, new RequireMemberAttribute());

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireMember_UsersMe_WithEmptyOrgId_Authorized()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/users/me", method: "GET");
        SetUserContext(context, userId, Guid.Empty);
        SetEndpoint(context, new RequireMemberAttribute());

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireMember_UsersMeSubpath_WithEmptyOrgId_Authorized()
    {
        // Arrange — /api/users/me/profile should also be allowed
        Guid userId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/users/me/profile", method: "PUT");
        SetUserContext(context, userId, Guid.Empty);
        SetEndpoint(context, new RequireMemberAttribute());

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().NotBe(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireMember_NonUserOnlyEndpoint_WithEmptyOrgId_ChecksMembership()
    {
        // Arrange — non-user-only endpoint with empty orgId should still check membership
        Guid userId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/workflows", method: "GET");
        SetUserContext(context, userId, Guid.Empty);
        SetEndpoint(context, new RequireMemberAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, Guid.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
        context.Response.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task InvokeAsync_RequireMember_MyOrganizations_PostMethod_WithEmptyOrgId_NotUserOnlyEndpoint()
    {
        // Arrange — POST to /api/organizations/my-organizations is NOT user-only (only GET is)
        Guid userId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/organizations/my-organizations", method: "POST");
        SetUserContext(context, userId, Guid.Empty);
        SetEndpoint(context, new RequireMemberAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, Guid.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
        context.Response.StatusCode.Should().Be(403);
    }

    #endregion

    #region Attribute priority (SuperAdmin > Admin > Member)

    [Fact]
    public async Task InvokeAsync_EndpointWithSuperAdminAndAdmin_UsesSuperAdminRequirement()
    {
        // Arrange — when both attributes are present, SuperAdmin takes priority
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/admin");
        SetUserContext(context, userId, orgId, isSuperAdmin: false);
        SetEndpoint(context, new RequireSuperAdminAttribute(), new RequireAdminAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert — should be forbidden because SuperAdmin check takes priority and fails
        context.Response.StatusCode.Should().Be(403);
        string body = await ReadResponseBodyAsync(context);
        body.Should().Contain("Super Admin access required");
    }

    #endregion

    #region Logging verification

    [Fact]
    public async Task InvokeAsync_RequireSuperAdmin_WhenForbidden_LogsWarning()
    {
        // Arrange — LoggerMessage checks IsEnabled before logging; mock must allow Warning
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/admin/settings");
        SetUserContext(context, userId, orgId, isSuperAdmin: false);
        SetEndpoint(context, new RequireSuperAdminAttribute());

        _loggerMock.Setup(l => l.IsEnabled(LogLevel.Warning)).Returns(true);
        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _loggerMock.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) => o.ToString()!.Contains(userId.ToString())),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_RequireAdmin_WhenForbidden_LogsWarning()
    {
        // Arrange — LoggerMessage checks IsEnabled before logging; mock must allow Warning
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/organizations/settings");
        SetUserContext(context, userId, orgId);
        SetEndpoint(context, new RequireAdminAttribute());

        _loggerMock.Setup(l => l.IsEnabled(LogLevel.Warning)).Returns(true);
        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _membershipRepositoryMock
            .Setup(r => r.IsAdminAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _loggerMock.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) => o.ToString()!.Contains(userId.ToString())),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_RequireMember_WhenForbidden_LogsWarning()
    {
        // Arrange — LoggerMessage checks IsEnabled before logging; mock must allow Warning
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/workflows");
        SetUserContext(context, userId, orgId);
        SetEndpoint(context, new RequireMemberAttribute());

        _loggerMock.Setup(l => l.IsEnabled(LogLevel.Warning)).Returns(true);
        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, orgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _loggerMock.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) => o.ToString()!.Contains(userId.ToString())),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region IsSuperAdmin context flag edge cases

    [Fact]
    public async Task InvokeAsync_RequireSuperAdmin_IsSuperAdminNotSet_FallsBackToRepository()
    {
        // Arrange — IsSuperAdmin not in context items at all
        Guid userId = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DefaultHttpContext context = CreateContext(path: "/api/admin/settings");
        context.Items["UserId"] = userId;
        context.Items["OrganizationId"] = orgId;
        // Not setting IsSuperAdmin
        SetEndpoint(context, new RequireSuperAdminAttribute());

        _membershipRepositoryMock
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _middleware.InvokeAsync(context, _authorizationService);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        _membershipRepositoryMock.Verify(
            r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Helpers

    private static DefaultHttpContext CreateContext(string path, string method = "GET")
    {
        DefaultHttpContext context = new();
        context.Response.Body = new MemoryStream();
        context.Request.Path = path;
        context.Request.Method = method;
        return context;
    }

    private static void SetUserContext(
        DefaultHttpContext context,
        Guid userId,
        Guid organizationId,
        bool isSuperAdmin = false)
    {
        context.Items["UserId"] = userId;
        context.Items["OrganizationId"] = organizationId;
        context.Items["IsSuperAdmin"] = isSuperAdmin;
    }

    private static void SetEndpoint(DefaultHttpContext context, params Attribute[] attributes)
    {
        List<object> metadata = [.. attributes];
        Endpoint endpoint = new(null, new EndpointMetadataCollection(metadata), "TestEndpoint");
        context.SetEndpoint(endpoint);
    }

    private static async Task<string> ReadResponseBodyAsync(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using StreamReader reader = new(context.Response.Body);
        return await reader.ReadToEndAsync();
    }

    #endregion
}
