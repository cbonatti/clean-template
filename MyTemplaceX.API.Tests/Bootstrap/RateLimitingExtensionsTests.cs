using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Threading.RateLimiting;
using FluentAssertions;
using MyTemplaceX.API.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MyTemplaceX.API.Tests.Bootstrap;

internal sealed class TestRateLimitLease : RateLimitLease
{
    public override bool IsAcquired => false;

    public override IEnumerable<string> MetadataNames => [];

    public override bool TryGetMetadata(string metadataName, out object? metadata)
    {
        metadata = null;
        return false;
    }

    protected override void Dispose(bool disposing)
    {
    }
}

public class RateLimitingExtensionsTests : IDisposable
{
    private readonly List<WebApplication> _apps = new();

    public void Dispose()
    {
        foreach (WebApplication app in _apps)
        {
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }

        GC.SuppressFinalize(this);
    }

    private static WebApplicationBuilder CreateBuilder(Dictionary<string, string?>? config = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = "Development";
        builder.Configuration.AddInMemoryCollection(config ?? new Dictionary<string, string?>());
        builder.Services.AddControllers();
        return builder;
    }

    [Fact]
    public void AddRateLimiting_WhenBuilderIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        WebApplicationBuilder? builder = null;

        // Act
        Action act = () => RateLimitingExtensions.AddRateLimiting(builder!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("builder");
    }

    [Fact]
    public void AddRateLimiting_WhenEnabled_RegistersRateLimiterServices()
    {
        // Arrange
        Dictionary<string, string?> config = new()
        {
            { "RateLimiting:Enabled", "true" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);

        // Act
        WebApplicationBuilder result = RateLimitingExtensions.AddRateLimiting(builder);
        WebApplication app = result.Build();
        _apps.Add(app);

        // Assert
        result.Should().BeSameAs(builder);
        ServiceDescriptor? rateLimitService = builder.Services
            .FirstOrDefault(s => s.ServiceType.Name.Contains("RateLimit"));
        rateLimitService.Should().NotBeNull();
    }

    [Fact]
    public void AddRateLimiting_WhenEnabled_ConfiguresRejectionStatusCodeAndOnRejected()
    {
        // Arrange
        Dictionary<string, string?> config = new()
        {
            { "RateLimiting:Enabled", "true" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);

        // Act
        RateLimitingExtensions.AddRateLimiting(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        RateLimiterOptions options = app.Services.GetRequiredService<IOptions<RateLimiterOptions>>().Value;

        // Assert
        options.RejectionStatusCode.Should().Be(StatusCodes.Status429TooManyRequests);
        options.OnRejected.Should().NotBeNull();
    }

    [Fact]
    public void AddRateLimiting_WhenDisabled_DoesNotRegisterRateLimiterServices()
    {
        // Arrange
        Dictionary<string, string?> config = new()
        {
            { "RateLimiting:Enabled", "false" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);

        // Act
        WebApplicationBuilder result = RateLimitingExtensions.AddRateLimiting(builder);
        WebApplication app = result.Build();
        _apps.Add(app);

        // Assert
        result.Should().BeSameAs(builder);
        ServiceDescriptor? rateLimitService = builder.Services
            .FirstOrDefault(s => s.ServiceType.Name.Contains("RateLimit"));
        rateLimitService.Should().BeNull();
    }

    [Fact]
    public void AddRateLimiting_WhenEnabledByDefault_RegistersRateLimiterServices()
    {
        // Arrange - no RateLimiting:Enabled key, default is true
        WebApplicationBuilder builder = CreateBuilder(new Dictionary<string, string?>());

        // Act
        WebApplicationBuilder result = RateLimitingExtensions.AddRateLimiting(builder);
        WebApplication app = result.Build();
        _apps.Add(app);

        // Assert
        result.Should().BeSameAs(builder);
        ServiceDescriptor? rateLimitService = builder.Services
            .FirstOrDefault(s => s.ServiceType.Name.Contains("RateLimit"));
        rateLimitService.Should().NotBeNull();
    }

    [Fact]
    public void AddRateLimiting_ReturnsSameBuilder()
    {
        // Arrange
        WebApplicationBuilder builder = CreateBuilder();

        // Act
        WebApplicationBuilder result = RateLimitingExtensions.AddRateLimiting(builder);

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public async Task AddRateLimiting_OnRejected_Writes429WithJsonErrorBody()
    {
        // Arrange
        Dictionary<string, string?> config = new()
        {
            { "RateLimiting:Enabled", "true" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);
        RateLimitingExtensions.AddRateLimiting(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        RateLimiterOptions options = app.Services.GetRequiredService<IOptions<RateLimiterOptions>>().Value;
        options.OnRejected.Should().NotBeNull();

        DefaultHttpContext httpContext = new();
        httpContext.Response.Body = new MemoryStream();

        OnRejectedContext onRejectedContext = new()
        {
            HttpContext = httpContext,
            Lease = new TestRateLimitLease(),
        };

        // Act
        await options.OnRejected!(onRejectedContext, CancellationToken.None);

        // Assert
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status429TooManyRequests);
        httpContext.Response.ContentType.Should().StartWith("application/json");

        httpContext.Response.Body.Position = 0;
        using StreamReader reader = new(httpContext.Response.Body, leaveOpen: true);
        string body = await reader.ReadToEndAsync();
        JsonDocument doc = JsonDocument.Parse(body);
        doc.RootElement.GetProperty("error").GetString()
            .Should().Be("Too many requests. Please try again later.");
    }

    [Fact]
    public void GetClientIpAddress_WhenXForwardedForPresent_ReturnsFirstIpTrimmed()
    {
        // Arrange - GetClientIpAddress is private, invoke via reflection
        DefaultHttpContext context = new();
        context.Request.Headers["X-Forwarded-For"] = "  192.168.1.1 , 10.0.0.1  ";

        MethodInfo method = typeof(RateLimitingExtensions).GetMethod(
            "GetClientIpAddress",
            BindingFlags.NonPublic | BindingFlags.Static)!;
        method.Should().NotBeNull();

        // Act
        string result = (string)method.Invoke(null, [context])!;

        // Assert
        result.Should().Be("192.168.1.1");
    }

    [Fact]
    public void GetClientIpAddress_WhenXForwardedForEmpty_UsesRemoteIpAddress()
    {
        // Arrange
        DefaultHttpContext context = new();
        context.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.1");

        MethodInfo method = typeof(RateLimitingExtensions).GetMethod(
            "GetClientIpAddress",
            BindingFlags.NonPublic | BindingFlags.Static)!;

        // Act
        string result = (string)method.Invoke(null, [context])!;

        // Assert
        result.Should().Be("127.0.0.1");
    }

    [Fact]
    public void GetClientIpAddress_WhenNoForwardedHeaderAndNullRemoteIp_ReturnsUnknown()
    {
        // Arrange
        DefaultHttpContext context = new();
        context.Connection.RemoteIpAddress = null;

        MethodInfo method = typeof(RateLimitingExtensions).GetMethod(
            "GetClientIpAddress",
            BindingFlags.NonPublic | BindingFlags.Static)!;

        // Act
        string result = (string)method.Invoke(null, [context])!;

        // Assert
        result.Should().Be("unknown");
    }

    [Fact]
    public async Task AddRateLimiting_GlobalPolicy_Applies100RequestsPerMinuteLimit()
    {
        // Arrange - global policy: PermitLimit=100, Window=1min, SegmentsPerWindow=4
        Dictionary<string, string?> config = new()
        {
            { "RateLimiting:Enabled", "true" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);
        builder.WebHost.UseTestServer();
        RateLimitingExtensions.AddRateLimiting(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        app.UseRateLimiter();
        app.MapGet("/global", () => "ok").RequireRateLimiting("global");

        await app.StartAsync();

        HttpClient client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "192.168.1.100");

        // Act - first 100 requests should succeed
        for (int i = 0; i < 100; i++)
        {
            HttpResponseMessage response = await client.GetAsync("/global");
            response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, "request {0} should succeed", i + 1);
        }

        // 101st request should be rate limited
        HttpResponseMessage rejectedResponse = await client.GetAsync("/global");

        // Assert
        rejectedResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task AddRateLimiting_AuthStrictPolicy_Applies5RequestsPer5MinutesLimit()
    {
        // Arrange - auth-strict policy: PermitLimit=5, Window=5min, SegmentsPerWindow=5
        Dictionary<string, string?> config = new()
        {
            { "RateLimiting:Enabled", "true" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);
        builder.WebHost.UseTestServer();
        RateLimitingExtensions.AddRateLimiting(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        app.UseRateLimiter();
        app.MapGet("/auth-strict", () => "ok").RequireRateLimiting("auth-strict");

        await app.StartAsync();

        HttpClient client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "10.0.0.50");

        // Act - first 5 requests should succeed
        for (int i = 0; i < 5; i++)
        {
            HttpResponseMessage response = await client.GetAsync("/auth-strict");
            response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, "request {0} should succeed", i + 1);
        }

        // 6th request should be rate limited
        HttpResponseMessage rejectedResponse = await client.GetAsync("/auth-strict");

        // Assert
        rejectedResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.TooManyRequests);
    }
}
