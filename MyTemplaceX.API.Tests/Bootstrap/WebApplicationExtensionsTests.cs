using FluentAssertions;
using MyTemplaceX.API.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MyTemplaceX.API.Tests.Bootstrap;

public class WebApplicationExtensionsTests : IDisposable
{
    private readonly List<WebApplication> _apps = new();

    public void Dispose()
    {
        foreach (WebApplication app in _apps)
        {
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static WebApplication CreateApp(string environment = "Development")
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = environment;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            { "ConnectionStrings:DefaultConnection", "Host=localhost;Database=test;Username=u;Password=p" },
        });
        builder.Services.AddControllers();
        builder.Services.AddRouting();
        builder.Services.AddEndpointsApiExplorer();
        builder.AddSwagger();
        builder.ConfigureCors();
        builder.AddRateLimiting();
        builder.AddCaching();
        builder.AddDataAccess();
        builder.Services.AddApiServices();
        builder.Services.AddHttpContextAccessor();
        WebApplication app = builder.Build();
        return app;
    }

    [Fact]
    public void UseAppPipeline_WhenAppIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        WebApplication? app = null;

        // Act
        Action act = () => WebApplicationExtensions.UseAppPipeline(app!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("app");
    }

    [Fact]
    public void UseAppPipeline_ReturnsSameApp()
    {
        // Arrange
        WebApplication app = CreateApp();
        _apps.Add(app);

        // Act
        WebApplication result = WebApplicationExtensions.UseAppPipeline(app);

        // Assert
        result.Should().BeSameAs(app);
    }

    [Fact]
    public void UseAppPipeline_WhenDevelopment_ConfiguresPipeline()
    {
        // Arrange
        WebApplication app = CreateApp("Development");
        _apps.Add(app);

        // Act - UseAppPipeline configures middleware and MapControllers
        WebApplication result = WebApplicationExtensions.UseAppPipeline(app);

        // Assert - pipeline was configured (no throw), and we get same app back
        result.Should().BeSameAs(app);
    }

    [Fact]
    public void UseAppPipeline_WhenProduction_ConfiguresPipeline()
    {
        // Arrange
        WebApplication app = CreateApp("Production");
        _apps.Add(app);

        // Act
        WebApplication result = WebApplicationExtensions.UseAppPipeline(app);

        // Assert
        result.Should().BeSameAs(app);
    }
}
