using System.Security.Claims;
using FluentAssertions;
using MyTemplaceX.API.Telemetry;
using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.AspNetCore.Http;
using Moq;

namespace MyTemplaceX.API.Tests.Telemetry;

public class JwtTokenTelemetryInitializerTests
{
    private readonly Mock<IHttpContextAccessor> _mockHttpContextAccessor;
    private readonly JwtTokenTelemetryInitializer _initializer;

    public JwtTokenTelemetryInitializerTests()
    {
        _mockHttpContextAccessor = new Mock<IHttpContextAccessor>();
        _initializer = new JwtTokenTelemetryInitializer(_mockHttpContextAccessor.Object);
    }

    private static HttpContext CreateAuthenticatedContext(string? sub = null, string? jti = null, object? organizationId = null, bool setOrganizationIdKey = false)
    {
        var claims = new List<Claim>();
        if (sub != null) claims.Add(new Claim("sub", sub));
        if (jti != null) claims.Add(new Claim("jti", jti));
        var identity = new ClaimsIdentity(claims, "Test");
        var user = new ClaimsPrincipal(identity);

        var context = new DefaultHttpContext { User = user };
        if (setOrganizationIdKey || organizationId != null)
            context.Items["OrganizationId"] = organizationId!;
        return context;
    }

    [Fact]
    public void Initialize_WhenTelemetryIsNull_ThrowsArgumentNullException()
    {
        Action act = () => _initializer.Initialize(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Initialize_WhenHttpContextIsNull_DoesNotModifyTelemetry()
    {
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns((HttpContext?)null);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Context.User.Id.Should().BeNull();
        telemetry.Properties.Should().NotContainKey("JwtJti");
    }

    [Fact]
    public void Initialize_WhenUserIsNotAuthenticated_DoesNotModifyTelemetry()
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal() };
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Context.User.Id.Should().BeNull();
        telemetry.Properties.Should().NotContainKey("JwtJti");
    }

    [Fact]
    public void Initialize_WhenUserIdentityIsNull_DoesNotModifyTelemetry()
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal() };
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Context.User.Id.Should().BeNull();
    }

    [Fact]
    public void Initialize_WhenUserHasSubClaim_SetsUserId()
    {
        const string sub = "user-123";
        var context = CreateAuthenticatedContext(sub: sub);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Context.User.Id.Should().Be(sub);
    }

    [Fact]
    public void Initialize_WhenUserHasNameIdentifierClaim_SetsUserId()
    {
        const string nameId = "name-id-456";
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, nameId) }, "Test");
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Context.User.Id.Should().Be(nameId);
    }

    [Fact]
    public void Initialize_WhenUserHasJtiClaim_AddsJwtJtiProperty()
    {
        const string jti = "token-id-789";
        var context = CreateAuthenticatedContext(sub: "u", jti: jti);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Properties.Should().ContainKey("JwtJti");
        telemetry.Properties["JwtJti"].Should().Be(jti);
    }

    [Fact]
    public void Initialize_WhenUserHasNoSubClaim_DoesNotSetUserId()
    {
        var context = CreateAuthenticatedContext(jti: "jti-only");
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Context.User.Id.Should().BeNull();
        telemetry.Properties["JwtJti"].Should().Be("jti-only");
    }

    [Fact]
    public void Initialize_WhenOrganizationIdExistsInContext_AddsOrganizationId()
    {
        var organizationId = Guid.NewGuid();
        var context = CreateAuthenticatedContext(sub: "u", organizationId: organizationId);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Properties.Should().ContainKey("OrganizationId");
        telemetry.Properties["OrganizationId"].Should().Be(organizationId.ToString());
    }

    [Fact]
    public void Initialize_WhenOrganizationIdKeyExistsButValueIsNull_DoesNotAddOrganizationIdProperty()
    {
        var context = CreateAuthenticatedContext(sub: "u", organizationId: null, setOrganizationIdKey: true);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Properties.Should().NotContainKey("OrganizationId");
    }

    [Fact]
    public void Initialize_WhenTelemetryDoesNotSupportProperties_DoesNotThrow()
    {
        var context = CreateAuthenticatedContext(sub: "u");
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetryMock = new Mock<ITelemetry>();
        telemetryMock.Setup(x => x.Context).Returns(new TelemetryContext());

        Action act = () => _initializer.Initialize(telemetryMock.Object);

        act.Should().NotThrow();
    }

    [Fact]
    public void Initialize_WithSubJtiAndOrganizationId_SetsAllProperties()
    {
        const string sub = "user-123";
        const string jti = "jti-456";
        var organizationId = Guid.NewGuid();
        var context = CreateAuthenticatedContext(sub: sub, jti: jti, organizationId: organizationId);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(context);
        var telemetry = new RequestTelemetry();

        _initializer.Initialize(telemetry);

        telemetry.Context.User.Id.Should().Be(sub);
        telemetry.Properties.Should().ContainKey("JwtJti");
        telemetry.Properties["JwtJti"].Should().Be(jti);
        telemetry.Properties.Should().ContainKey("OrganizationId");
        telemetry.Properties["OrganizationId"].Should().Be(organizationId.ToString());
    }
}
