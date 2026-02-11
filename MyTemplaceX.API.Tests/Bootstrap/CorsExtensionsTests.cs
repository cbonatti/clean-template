using FluentAssertions;
using MyTemplaceX.API.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MyTemplaceX.API.Tests.Bootstrap;

public class CorsExtensionsTests : IDisposable
{
    private readonly List<WebApplication> _apps = new();

    public void Dispose()
    {
        foreach (WebApplication app in _apps)
        {
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static WebApplicationBuilder CreateBuilder(string environment = "Development")
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = environment;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>());
        builder.Services.AddControllers();
        return builder;
    }

    [Fact]
    public void ConfigureCors_WhenBuilderIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        WebApplicationBuilder? builder = null;

        // Act
        Action act = () => CorsExtensions.ConfigureCors(builder!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("builder");
    }

    [Fact]
    public void ConfigureCors_RegistersCorsServices()
    {
        // Arrange
        WebApplicationBuilder builder = CreateBuilder();

        // Act
        WebApplicationBuilder result = CorsExtensions.ConfigureCors(builder);
        WebApplication app = result.Build();
        _apps.Add(app);

        // Assert
        result.Should().BeSameAs(builder);
        ServiceDescriptor? corsService = builder.Services
            .FirstOrDefault(s => s.ServiceType.Name.Contains("Cors"));
        corsService.Should().NotBeNull();
    }

    [Fact]
    public void ConfigureCors_ReturnsSameBuilder()
    {
        // Arrange
        WebApplicationBuilder builder = CreateBuilder();

        // Act
        WebApplicationBuilder result = CorsExtensions.ConfigureCors(builder);

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void ConfigureCors_WhenDevelopment_AddsLocalhostOriginToPolicy()
    {
        // Arrange
        WebApplicationBuilder builder = CreateBuilder("Development");

        // Act
        CorsExtensions.ConfigureCors(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        CorsOptions corsOptions = app.Services.GetRequiredService<IOptions<CorsOptions>>().Value;
        CorsPolicy policy = corsOptions.GetPolicy("Default");

        // Assert
        policy.Should().NotBeNull();
        policy.Origins.Should().Contain("http://localhost:3000");
        policy.Origins.Should().Contain("https://www.maestroflow.com.br");
        policy.AllowAnyMethod.Should().BeTrue();
        policy.AllowAnyHeader.Should().BeTrue();
    }

    [Fact]
    public void ConfigureCors_WhenProduction_AddsOnlyMaestroflowOriginToPolicy()
    {
        // Arrange
        WebApplicationBuilder builder = CreateBuilder("Production");

        // Act
        CorsExtensions.ConfigureCors(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        CorsOptions corsOptions = app.Services.GetRequiredService<IOptions<CorsOptions>>().Value;
        CorsPolicy policy = corsOptions.GetPolicy("Default");

        // Assert
        policy.Should().NotBeNull();
        policy.Origins.Should().NotContain("http://localhost:3000");
        policy.Origins.Should().Contain("https://www.maestroflow.com.br");
        policy.AllowAnyMethod.Should().BeTrue();
        policy.AllowAnyHeader.Should().BeTrue();
    }

    [Fact]
    public void ConfigureCors_WhenStaging_AddsOnlyMaestroflowOriginToPolicy()
    {
        // Arrange
        WebApplicationBuilder builder = CreateBuilder("Staging");

        // Act
        CorsExtensions.ConfigureCors(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        CorsOptions corsOptions = app.Services.GetRequiredService<IOptions<CorsOptions>>().Value;
        CorsPolicy policy = corsOptions.GetPolicy("Default");

        // Assert
        policy.Should().NotBeNull();
        policy.Origins.Should().NotContain("http://localhost:3000");
        policy.Origins.Should().Contain("https://www.maestroflow.com.br");
    }
}
