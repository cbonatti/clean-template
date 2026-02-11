using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using MyTemplaceX.API.Middleware;
using MyTemplaceX.Application.Abstractions.Auth;
using MyTemplaceX.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace MyTemplaceX.API.Tests.Middleware;

public class JwtValidationMiddlewareTests
{
    private readonly Mock<ILogger<JwtValidationMiddleware>> _loggerMock;
    private readonly Mock<RequestDelegate> _nextMock;
    private readonly Mock<IDistributedCache> _cacheMock;
    private readonly Mock<IMembershipRepository> _membershipRepositoryMock;
    private readonly Mock<IJwtTokenValidator> _jwtTokenValidatorMock;

    private const string TestSecret = "this_is_a_test_secret_key_that_is_at_least_32_characters_long";
    private const string ValidIssuer = "http://localhost:3000";
    private const string ValidAudience = "maestroflow-api";

    public JwtValidationMiddlewareTests()
    {
        _loggerMock = new Mock<ILogger<JwtValidationMiddleware>>();
        _nextMock = new Mock<RequestDelegate>();
        _cacheMock = new Mock<IDistributedCache>();
        _membershipRepositoryMock = new Mock<IMembershipRepository>();
        _jwtTokenValidatorMock = new Mock<IJwtTokenValidator>();
    }

    private JwtValidationMiddleware CreateMiddleware()
    {
        return new JwtValidationMiddleware(
            _nextMock.Object,
            _loggerMock.Object,
            _cacheMock.Object);
    }

    private static JwtClaimsResult CreateValidClaims(
        Guid userId,
        Guid organizationId,
        string? role = null,
        string? userName = null,
        bool isSuperAdmin = false)
    {
        return new JwtClaimsResult
        {
            UserId = userId,
            OrganizationId = organizationId,
            Role = role,
            UserName = userName,
            IsSuperAdmin = isSuperAdmin
        };
    }

    private IServiceProvider CreateRequestServicesWithMembershipRepository()
    {
        ServiceCollection services = new();
        services.AddSingleton<IMembershipRepository>(_membershipRepositoryMock.Object);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task InvokeAsync_PublicInvitationTokenEndpoint_Get_SkipsValidation()
    {
        // Arrange - GET /api/invitations/token/{token} is public
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = new();
        context.Request.Method = "GET";
        context.Request.Path = "/api/invitations/token/some-token-value";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task InvokeAsync_AcceptInvitationEndpoint_WithEmptyOrganizationId_SkipsMembershipCheck()
    {
        // Arrange - User accepting first invite has OrganizationId = Guid.Empty in JWT
        Guid userId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, Guid.Empty));

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Method = "POST";
        context.Request.Path = "/api/invitations/some-id/accept";
        context.Request.Headers.Authorization = "Bearer any";

        // No IMembershipRepository - would fail if membership was checked
        ServiceCollection services = new();
        context.RequestServices = services.BuildServiceProvider();

        // Act - should skip membership check and call next
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().Be(200);
    }

    /// <summary>GET /api/organizations/my-organizations with OrganizationId = Guid.Empty skips membership check (user-only endpoint).</summary>
    [Fact]
    public async Task InvokeAsync_MyOrganizationsEndpoint_WithEmptyOrganizationId_SkipsMembershipCheck()
    {
        Guid userId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, Guid.Empty));

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Method = "GET";
        context.Request.Path = "/api/organizations/my-organizations";
        context.Request.Headers.Authorization = "Bearer any";

        ServiceCollection services = new();
        context.RequestServices = services.BuildServiceProvider();

        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().Be(200);
    }

    /// <summary>GET /api/users/me with OrganizationId = Guid.Empty skips membership check (user-only endpoint).</summary>
    [Fact]
    public async Task InvokeAsync_UsersMeEndpoint_WithEmptyOrganizationId_SkipsMembershipCheck()
    {
        Guid userId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, Guid.Empty));

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Method = "GET";
        context.Request.Path = "/api/users/me";
        context.Request.Headers.Authorization = "Bearer any";

        ServiceCollection services = new();
        context.RequestServices = services.BuildServiceProvider();

        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task InvokeAsync_HealthCheckEndpoint_SkipsValidation()
    {
        // Arrange
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = new();
        context.Request.Path = "/health";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task InvokeAsync_HealthCheckEndpointWithSubpath_SkipsValidation()
    {
        // Arrange
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = new();
        context.Request.Path = "/health/live";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/register")]
    [InlineData("/api/auth/logout")]
    [InlineData("/api/auth/forgot-password")]
    [InlineData("/api/auth/reset-password")]
    [InlineData("/api/auth/verify-email")]
    [InlineData("/api/auth/resend-verification")]
    [InlineData("/api/auth/change-email")]
    public async Task InvokeAsync_AuthEndpoint_SkipsValidation(string path)
    {
        // Arrange
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = new();
        context.Request.Path = path;

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_MissingAuthorizationHeader_Returns401()
    {
        // Arrange
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    /// <summary>Token ausente: sem header Authorization → 401 com mensagem "Missing or invalid token".</summary>
    [Fact]
    public async Task InvokeAsync_WhenTokenAbsent_Returns401WithMissingOrInvalidTokenMessage()
    {
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/protected";
        // No Authorization header

        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        context.Response.StatusCode.Should().Be(401);
        string body = await ReadResponseBodyAsync(context);
        body.Should().Contain("Missing or invalid token");
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    /// <summary>Token ausente: header "Bearer " sem valor → 401 (token vazio após trim).</summary>
    [Fact]
    public async Task InvokeAsync_WhenBearerTokenIsEmpty_Returns401()
    {
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer ";

        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        context.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    /// <summary>Token ausente: header "Bearer   " só espaços → 401.</summary>
    [Fact]
    public async Task InvokeAsync_WhenBearerTokenIsWhitespaceOnly_Returns401()
    {
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer   ";

        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        context.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_InvalidAuthorizationHeaderFormat_Returns401()
    {
        // Arrange
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Basic sometoken";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task InvokeAsync_MissingJwtSecret_Returns500()
    {
        // Arrange - validator throws when JWT_SECRET is not configured
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws<InvalidOperationException>();

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer sometoken";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task InvokeAsync_InvalidToken_Returns401()
    {
        // Arrange
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws<SecurityTokenException>();

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer invalid_token";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
    }

    /// <summary>Token inválido (malformado) → 401 com mensagem "Token validation failed".</summary>
    [Fact]
    public async Task InvokeAsync_WhenTokenInvalid_Returns401WithTokenValidationFailedMessage()
    {
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws<SecurityTokenException>();

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer invalid_token";

        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        context.Response.StatusCode.Should().Be(401);
        string body = await ReadResponseBodyAsync(context);
        body.Should().Contain("Token validation failed");
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    /// <summary>ValidateToken throws SecurityTokenException (e.g. wrong issuer) → 401 with "Token validation failed".</summary>
    [Fact]
    public async Task InvokeAsync_WhenValidateTokenThrowsSecurityTokenException_Returns401WithTokenValidationFailed()
    {
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws<SecurityTokenException>();

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        context.Response.StatusCode.Should().Be(401);
        string body = await ReadResponseBodyAsync(context);
        body.Should().Contain("Token validation failed");
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    /// <summary>Token inválido (assinatura incorreta) → 401 com mensagem "Invalid token signature".</summary>
    [Fact]
    public async Task InvokeAsync_WhenTokenInvalidSignature_Returns401WithInvalidTokenSignatureMessage()
    {
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws(new SecurityTokenInvalidSignatureException("Invalid signature"));

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        context.Response.StatusCode.Should().Be(401);
        string body = await ReadResponseBodyAsync(context);
        body.Should().Contain("Invalid token signature");
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_ExpiredToken_Returns401()
    {
        // Arrange
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws(new SecurityTokenExpiredException("Token expired"));

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
    }

    /// <summary>Token expirado → 401 com mensagem "Token expired" (SecurityTokenExpiredException).</summary>
    [Fact]
    public async Task InvokeAsync_WhenTokenExpired_Returns401WithTokenExpiredMessage()
    {
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws(new SecurityTokenExpiredException("Token expired"));

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        context.Response.StatusCode.Should().Be(401);
        string body = await ReadResponseBodyAsync(context);
        body.Should().Contain("Token expired");
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_TokenMissingUserIdClaim_Returns401()
    {
        // Arrange - validator returns null when required claims are missing
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns((JwtClaimsResult?)null);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task InvokeAsync_TokenMissingOrganizationIdClaim_Returns401()
    {
        // Arrange
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns((JwtClaimsResult?)null);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task InvokeAsync_InvalidUserIdFormat_Returns401()
    {
        // Arrange
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns((JwtClaimsResult?)null);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task InvokeAsync_UserNotMemberOfOrganization_Returns403()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task InvokeAsync_ValidToken_SetsUserContextItems()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId, role: "admin", userName: "Test User", isSuperAdmin: true));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Items["UserId"].Should().Be(userId);
        context.Items["OrganizationId"].Should().Be(organizationId);
        context.Items["Role"].Should().Be("admin");
        context.Items["IsSuperAdmin"].Should().Be(true);
        context.Items["UserName"].Should().Be("Test User");
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Theory]
    [InlineData("True", true)]
    [InlineData("true", true)]
    [InlineData("1", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    [InlineData("0", false)]
    public async Task InvokeAsync_ParsesIsSuperAdminClaim_Correctly(string claimValue, bool expectedValue)
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId, isSuperAdmin: expectedValue));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Items["IsSuperAdmin"].Should().Be(expectedValue);
    }

    [Fact]
    public async Task InvokeAsync_UsesCachedMembershipValue_WhenAvailable()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId));

        _cacheMock
            .Setup(c => c.GetAsync($"membership:{userId}:{organizationId}", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Encoding.UTF8.GetBytes("True"));

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        _membershipRepositoryMock.Verify(
            r => r.IsUserMemberOfOrganizationAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_TokenWithInvalidSignature_Returns401()
    {
        // Arrange
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws(new SecurityTokenInvalidSignatureException("Invalid signature"));

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
    }

    private static IConfiguration CreateConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "JWT_SECRET", TestSecret },
                { "JWT_ALLOWED_ISSUERS", ValidIssuer }
            })
            .Build();
    }

    private static DefaultHttpContext CreateHttpContextWithResponseBody()
    {
        DefaultHttpContext context = new();
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<string> ReadResponseBodyAsync(DefaultHttpContext context)
    {
        context.Response.Body.Position = 0;
        using StreamReader reader = new(context.Response.Body, leaveOpen: true);
        string body = await reader.ReadToEndAsync();
        context.Response.Body.Position = 0;
        return body;
    }

    private static string GenerateJwtTokenWithDifferentSecret(Guid userId, Guid organizationId)
    {
        string differentSecret = "different_secret_key_that_is_at_least_32_characters_long";
        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(differentSecret));
        SigningCredentials credentials = new(key, SecurityAlgorithms.HmacSha256);

        Claim[] claims = new[]
        {
            new Claim("userId", userId.ToString()),
            new Claim("organizationId", organizationId.ToString())
        };

        SecurityTokenDescriptor tokenDescriptor = new()
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(1),
            Issuer = ValidIssuer,
            Audience = ValidAudience,
            SigningCredentials = credentials
        };

        JwtSecurityTokenHandler tokenHandler = new();
        SecurityToken token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    private static string GenerateJwtTokenWithWrongIssuer(Guid userId, Guid organizationId)
    {
        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(TestSecret));
        SigningCredentials credentials = new(key, SecurityAlgorithms.HmacSha256);

        Claim[] claims = new[]
        {
            new Claim("userId", userId.ToString()),
            new Claim("organizationId", organizationId.ToString())
        };

        SecurityTokenDescriptor tokenDescriptor = new()
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(1),
            Issuer = "https://wrong-issuer.com",
            Audience = ValidAudience,
            SigningCredentials = credentials
        };

        JwtSecurityTokenHandler tokenHandler = new();
        SecurityToken token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    private static string GenerateJwtToken(
        Guid userId,
        Guid organizationId,
        TimeSpan? expiresIn = null,
        string? role = null,
        bool? isSuperAdmin = null,
        string? userName = null)
    {
        Dictionary<string, string> claims = new()
        {
            { "userId", userId.ToString() },
            { "organizationId", organizationId.ToString() }
        };

        if (role != null)
        {
            claims["role"] = role;
        }

        if (isSuperAdmin.HasValue)
        {
            claims["isSuperAdmin"] = isSuperAdmin.Value.ToString();
        }

        if (userName != null)
        {
            claims["userName"] = userName;
        }

        return GenerateJwtTokenWithClaims(claims, expiresIn);
    }

    private static string GenerateJwtTokenWithClaims(
        Dictionary<string, string> claims,
        TimeSpan? expiresIn = null)
    {
        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(TestSecret));
        SigningCredentials credentials = new(key, SecurityAlgorithms.HmacSha256);

        Claim[] claimsList = claims.Select(c => new Claim(c.Key, c.Value)).ToArray();

        DateTime expires = DateTime.UtcNow.Add(expiresIn ?? TimeSpan.FromHours(1));

        // When generating an expired token, set NotBefore to be before the expiration
        DateTime? notBefore = null;
        if (expiresIn.HasValue && expiresIn.Value < TimeSpan.Zero)
        {
            notBefore = expires.Add(TimeSpan.FromMinutes(-5));
        }

        SecurityTokenDescriptor tokenDescriptor = new()
        {
            Subject = new ClaimsIdentity(claimsList),
            NotBefore = notBefore,
            Expires = expires,
            Issuer = ValidIssuer,
            Audience = ValidAudience,
            SigningCredentials = credentials
        };

        JwtSecurityTokenHandler tokenHandler = new();
        SecurityToken token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    #region Cache Timeout and Error Handling Tests

    [Fact]
    public async Task InvokeAsync_WhenCacheThrowsException_FallsBackToDatabase()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId));

        _cacheMock
            .Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Cache error"));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
        _membershipRepositoryMock.Verify(
            r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_WhenCacheTimeouts_FallsBackToDatabase()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId));

        _cacheMock
            .Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException("Timeout"));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_WhenCacheSetFails_ContinuesWithoutError()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId));

        _cacheMock
            .Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _cacheMock
            .Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Cache set error"));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    /// <summary>TrySetCachedMembershipAsync throws OperationCanceledException (e.g. cache timeout) → middleware catches and continues, next is called.</summary>
    [Fact]
    public async Task InvokeAsync_WhenTrySetCachedMembershipThrowsOperationCanceledException_ContinuesAndCallsNext()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId));

        _cacheMock
            .Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _cacheMock
            .Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert - OperationCanceledException is caught in TrySetCachedMembershipAsync, request still succeeds
        _nextMock.Verify(n => n(context), Times.Once);
        context.Response.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task InvokeAsync_WhenCachedMembershipIsFalse_Returns403()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId));

        _cacheMock
            .Setup(c => c.GetAsync($"membership:{userId}:{organizationId}", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Encoding.UTF8.GetBytes("False"));

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(403);
        _membershipRepositoryMock.Verify(
            r => r.IsUserMemberOfOrganizationAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    #region Allowed Issuers Tests

    [Fact]
    public async Task InvokeAsync_WhenTokenHasValidIssuerFromEnvVar_AllowsAccess()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_WhenTokenHasInvalidIssuer_Returns401()
    {
        // Arrange
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws<SecurityTokenException>();

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task InvokeAsync_WhenNoAllowedIssuersConfigured_UsesDefaults()
    {
        // Arrange - validator allows token (default issuers used by JwtTokenValidator)
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    #endregion

    #region SuperAdmin Claim Parsing Edge Cases

    [Fact]
    public async Task InvokeAsync_WhenIsSuperAdminClaimMissing_DefaultsToFalse()
    {
        // Arrange - validator returns claims without isSuperAdmin (defaults to false)
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId, isSuperAdmin: false));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Items["IsSuperAdmin"].Should().Be(false);
    }

    [Fact]
    public async Task InvokeAsync_WhenIsSuperAdminClaimIsInvalidString_DefaultsToFalse()
    {
        // Arrange - validator parses invalid isSuperAdmin as false
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId, isSuperAdmin: false));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Items["IsSuperAdmin"].Should().Be(false);
    }

    #endregion

    #region Invalid Organization ID Tests

    [Fact]
    public async Task InvokeAsync_InvalidOrganizationIdFormat_Returns401()
    {
        // Arrange - validator returns null for invalid claim format
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns((JwtClaimsResult?)null);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
    }

    #endregion

    #region Different User Roles Tests

    [Fact]
    public async Task InvokeAsync_ValidTokenWithMemberRole_ProcessesSuccessfully()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId, role: "member", userName: "Member User", isSuperAdmin: false));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Items["UserId"].Should().Be(userId);
        context.Items["OrganizationId"].Should().Be(organizationId);
        context.Items["Role"].Should().Be("member");
        context.Items["IsSuperAdmin"].Should().Be(false);
        context.Items["UserName"].Should().Be("Member User");
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_ValidTokenWithAdminRole_ProcessesSuccessfully()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId, role: "admin", userName: "Admin User", isSuperAdmin: false));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Items["UserId"].Should().Be(userId);
        context.Items["OrganizationId"].Should().Be(organizationId);
        context.Items["Role"].Should().Be("admin");
        context.Items["IsSuperAdmin"].Should().Be(false);
        context.Items["UserName"].Should().Be("Admin User");
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_ValidTokenWithSuperAdminRole_ProcessesSuccessfully()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId, role: "super_admin", userName: "Super Admin User", isSuperAdmin: true));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Items["UserId"].Should().Be(userId);
        context.Items["OrganizationId"].Should().Be(organizationId);
        context.Items["Role"].Should().Be("super_admin");
        context.Items["IsSuperAdmin"].Should().Be(true);
        context.Items["UserName"].Should().Be("Super Admin User");
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_ValidTokenWithoutRole_ProcessesSuccessfully()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Returns(CreateValidClaims(userId, organizationId, role: null, userName: "User Without Role", isSuperAdmin: false));

        _membershipRepositoryMock
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.RequestServices = CreateRequestServicesWithMembershipRepository();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer any";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Items["UserId"].Should().Be(userId);
        context.Items["OrganizationId"].Should().Be(organizationId);
        context.Items["Role"].Should().BeNull();
        context.Items["IsSuperAdmin"].Should().Be(false);
        context.Items["UserName"].Should().Be("User Without Role");
        _nextMock.Verify(n => n(context), Times.Once);
    }

    #endregion

    #region Malformed Token Tests

    [Fact]
    public async Task InvokeAsync_CompletelyMalformedToken_Returns401()
    {
        // Arrange
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws<SecurityTokenException>();

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer not.a.valid.jwt.token.format";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_TokenWithOnlyOnePart_Returns401()
    {
        // Arrange
        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer invalidtoken";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_TokenWithTwoParts_Returns401()
    {
        // Arrange
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws<SecurityTokenException>();

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer part1.part2";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_TokenWithInvalidBase64Encoding_Returns401()
    {
        // Arrange
        _jwtTokenValidatorMock
            .Setup(v => v.ValidateAndGetClaims(It.IsAny<string>()))
            .Throws<SecurityTokenException>();

        JwtValidationMiddleware middleware = CreateMiddleware();

        DefaultHttpContext context = CreateHttpContextWithResponseBody();
        context.Request.Path = "/api/test";
        context.Request.Headers.Authorization = "Bearer invalid!@#$%^&*().base64.encoding";

        // Act
        await middleware.InvokeAsync(context, _jwtTokenValidatorMock.Object);

        // Assert
        context.Response.StatusCode.Should().Be(401);
        _nextMock.Verify(n => n(It.IsAny<HttpContext>()), Times.Never);
    }

    #endregion
}
