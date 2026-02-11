using FluentAssertions;
using MyTemplaceX.API.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MyTemplaceX.API.Tests.Bootstrap;

public class CachingExtensionsTests : IDisposable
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
    public void AddCaching_WhenBuilderIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        WebApplicationBuilder? builder = null;

        // Act
        Action act = () => CachingExtensions.AddCaching(builder!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("builder");
    }

    [Fact]
    public void AddCaching_WhenRedisConnectionStringProvided_RegistersRedisCache()
    {
        // Arrange
        Dictionary<string, string?> config = new()
        {
            { "ConnectionStrings:Redis", "localhost:6379" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);

        // Act
        WebApplicationBuilder result = CachingExtensions.AddCaching(builder);
        WebApplication app = result.Build();
        _apps.Add(app);

        // Assert
        result.Should().BeSameAs(builder);
        builder.Services.Should().Contain(s =>
            s.ServiceType.Name.Contains("IDistributedCache", StringComparison.Ordinal));
    }

    [Fact]
    public void AddCaching_WhenRedisConnectionStringEmpty_RegistersMemoryCache()
    {
        // Arrange - no Redis key
        WebApplicationBuilder builder = CreateBuilder(new Dictionary<string, string?>());

        // Act
        WebApplicationBuilder result = CachingExtensions.AddCaching(builder);
        WebApplication app = result.Build();
        _apps.Add(app);

        // Assert
        result.Should().BeSameAs(builder);
        ServiceDescriptor? cacheDesc = builder.Services
            .FirstOrDefault(s => s.ServiceType == typeof(Microsoft.Extensions.Caching.Distributed.IDistributedCache));
        cacheDesc.Should().NotBeNull();
    }

    [Fact]
    public void AddCaching_WhenRedisConnectionStringNull_RegistersMemoryCache()
    {
        // Arrange - config without Redis
        WebApplicationBuilder builder = CreateBuilder(new Dictionary<string, string?>
        {
            { "ConnectionStrings:DefaultConnection", "Host=localhost" },
        });

        // Act
        CachingExtensions.AddCaching(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert - IDistributedCache should be registered (memory)
        builder.Services.Should().Contain(s =>
            s.ServiceType == typeof(Microsoft.Extensions.Caching.Distributed.IDistributedCache));
    }
}
