using FluentAssertions;
using MyTemplaceX.API.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MyTemplaceX.API.Tests.Bootstrap;

public class DataAccessExtensionsTests : IDisposable
{
    private readonly List<WebApplication> _apps = new();

    public void Dispose()
    {
        foreach (WebApplication app in _apps)
        {
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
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
    public void AddDataAccess_WhenBuilderIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        WebApplicationBuilder? builder = null;

        // Act
        Action act = () => DataAccessExtensions.AddDataAccess(builder!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("builder");
    }

    [Fact]
    public void AddDataAccess_WhenConnectionStringInConfig_RegistersDbContext()
    {
        // Arrange
        Dictionary<string, string?> config = new()
        {
            { "ConnectionStrings:DefaultConnection", "Host=localhost;Database=test;Username=u;Password=p" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);

        // Act
        WebApplicationBuilder result = DataAccessExtensions.AddDataAccess(builder);
        WebApplication app = result.Build();
        _apps.Add(app);

        // Assert
        result.Should().BeSameAs(builder);
        ServiceDescriptor? dbContext = builder.Services
            .FirstOrDefault(s => s.ServiceType == typeof(ApplicationDbContext));
        dbContext.Should().NotBeNull();
        dbContext!.Lifetime.Should().Be(Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddDataAccess_WhenConnectionStringMissing_UsesDatabaseUrlEnvVar()
    {
        // Arrange
        Environment.SetEnvironmentVariable("DATABASE_URL", "postgresql://user:pass@localhost:5432/db");
        WebApplicationBuilder builder = CreateBuilder(new Dictionary<string, string?>
        {
            { "ConnectionStrings:DefaultConnection", null! },
        });
        builder.Configuration["ConnectionStrings:DefaultConnection"] = null;

        // Act
        DataAccessExtensions.AddDataAccess(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert - DbContext should still be registered (builder reads env in AddDataAccess)
        builder.Services.Should().Contain(s => s.ServiceType == typeof(ApplicationDbContext));

        // Cleanup
        Environment.SetEnvironmentVariable("DATABASE_URL", null);
    }

    [Fact]
    public void AddDataAccess_ReturnsSameBuilder()
    {
        // Arrange
        Dictionary<string, string?> config = new()
        {
            { "ConnectionStrings:DefaultConnection", "Host=localhost;Database=test;Username=u;Password=p" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);

        // Act
        WebApplicationBuilder result = DataAccessExtensions.AddDataAccess(builder);

        // Assert
        result.Should().BeSameAs(builder);
    }
}
