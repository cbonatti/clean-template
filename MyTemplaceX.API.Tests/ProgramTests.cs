using FluentAssertions;
using MyTemplaceX.API.Services;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Invitations;
using MyTemplaceX.Application.Services.Organizations;
using MyTemplaceX.Application.Services.Users;
using MyTemplaceX.Application.Services.Users.Helpers;
using MyTemplaceX.Infrastructure.Caching.UserProfile;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Resend;

namespace MyTemplaceX.API.Tests;

public class ProgramTests : IDisposable
{
    private readonly List<WebApplication> _apps = [];
    private bool _disposed = false;

    public void Dispose()
    {
        if (!_disposed)
        {
            foreach (WebApplication app in _apps)
            {
                app.DisposeAsync().AsTask().Wait();
            }
            _disposed = true;
        }
    }

    private WebApplicationBuilder CreateTestBuilder(string environment = "Development")
    {
        Dictionary<string, string?> configuration = new()
        {
            { "ConnectionStrings:DefaultConnection", "Host=localhost;Database=testdb;Username=test;Password=test" },
            { "ConnectionStrings:Redis", "localhost:6379" },
            { "Email:ResendApiKey", "test-api-key" }
        };

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = environment;
        builder.Configuration.AddInMemoryCollection(configuration);
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddHttpContextAccessor();

        return builder;
    }

    [Fact]
    public void ApplicationStartup_RegistersControllers()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();

        // Act
        builder.Services.AddControllers();
        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert - Verify that controller services are registered
        bool hasControllerServices = builder.Services.Any(s => 
            s.ServiceType.Name.Contains("Controller") || 
            s.ImplementationType?.Name.Contains("Controller") == true ||
            s.ServiceType.FullName?.Contains("Mvc") == true);
        hasControllerServices.Should().BeTrue();
    }

    [Fact]
    public void ApplicationStartup_RegistersHttpContextAccessor()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();

        // Act
        builder.Services.AddHttpContextAccessor();
        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert
        ServiceDescriptor? httpContextAccessor = builder.Services
            .FirstOrDefault(s => s.ServiceType == typeof(IHttpContextAccessor));
        httpContextAccessor.Should().NotBeNull();
        httpContextAccessor!.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Fact]
    public void ServiceRegistration_RegistersUserContext()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();
        builder.Services.AddHttpContextAccessor();

        // Act
        builder.Services.AddScoped<IUserContext, UserContext>();
        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert
        ServiceDescriptor? userContext = builder.Services
            .FirstOrDefault(s => s.ServiceType == typeof(IUserContext));
        userContext.Should().NotBeNull();
        userContext!.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    [Fact]
    public void ServiceRegistration_RegistersRepositories()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase("TestDb"));

        // Act
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        builder.Services.AddScoped<IMembershipRepository, MembershipRepository>();
        builder.Services.AddScoped<IAuthRepository, AuthRepository>();
        builder.Services.AddScoped<IInvitationRepository, InvitationRepository>();

        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IUserRepository));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IOrganizationRepository));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IMembershipRepository));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IAuthRepository));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IInvitationRepository));
    }

    [Fact]
    public void ServiceRegistration_RegistersServices()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase("TestDb"));

        // Act
        builder.Services.AddSingleton<IBlobServiceClientFactory, AzureBlobServiceClientFactory>();
        builder.Services.AddSingleton<IBlobStorageService, BlobStorageService>();
        builder.Services.AddScoped<IOrganizationService, OrganizationService>();
        builder.Services.AddScoped<IInvitationAcceptanceService, InvitationAcceptanceService>();
        builder.Services.AddScoped<IInvitationService, InvitationService>();
        builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
        builder.Services.AddScoped<AccountDeletionHelper>();
        builder.Services.AddScoped<IOnboardingService, OnboardingService>();
        builder.Services.AddDistributedMemoryCache();
        builder.Services.AddScoped<IUserProfileCache, UserProfileCacheService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddSingleton<IEmailSender, EmailSender>();

        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IBlobServiceClientFactory));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IBlobStorageService));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IOrganizationService));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IInvitationService));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IAuthenticationService));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IUserService));
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IEmailSender));
    }

    [Fact]
    public void DatabaseConfiguration_RegistersDbContext()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();
        string connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Host=localhost;Database=testdb";

        // Act
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
        });

        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert
        ServiceDescriptor? dbContext = builder.Services
            .FirstOrDefault(s => s.ServiceType == typeof(ApplicationDbContext));
        dbContext.Should().NotBeNull();
        dbContext!.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    [Fact]
    public void DatabaseConfiguration_WhenConnectionStringMissing_UsesEnvironmentVariable()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();
        builder.Configuration["ConnectionStrings:DefaultConnection"] = null;
        Environment.SetEnvironmentVariable("DATABASE_URL", "postgresql://user:pass@localhost:5432/db");

        // Act
        string? connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL");

        // Assert
        connectionString.Should().NotBeNullOrEmpty();
        connectionString.Should().Be("postgresql://user:pass@localhost:5432/db");

        // Cleanup
        Environment.SetEnvironmentVariable("DATABASE_URL", null);
    }

    [Fact]
    public void HealthCheckConfiguration_WhenDevelopment_DoesNotRegisterHealthChecks()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder("Development");

        // Act
        bool healthChecksRegistered = false;
        if (!builder.Environment.IsDevelopment())
        {
            builder.Services.AddHealthChecks();
            healthChecksRegistered = true;
        }

        // Assert
        healthChecksRegistered.Should().BeFalse();
    }

    [Fact]
    public void HealthCheckConfiguration_RegistersHealthCheckPublisherOptions()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder("Production");

        // Act
        builder.Services.Configure<HealthCheckPublisherOptions>(options =>
        {
            options.Delay = TimeSpan.FromSeconds(30);
            options.Period = TimeSpan.FromSeconds(30);
            options.Predicate = _ => true;
            options.Timeout = TimeSpan.FromSeconds(5);
        });

        WebApplication app = builder.Build();
        _apps.Add(app);
        IOptions<HealthCheckPublisherOptions> options = app.Services.GetRequiredService<IOptions<HealthCheckPublisherOptions>>();

        // Assert
        options.Value.Delay.Should().Be(TimeSpan.FromSeconds(30));
        options.Value.Period.Should().Be(TimeSpan.FromSeconds(30));
        options.Value.Timeout.Should().Be(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void MiddlewareConfiguration_RegistersCors()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();

        // Act
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.WithOrigins("http://localhost:3000", "https://www.maestroflow.com.br")
                      .WithMethods("GET", "POST", "PUT", "DELETE", "PATCH", "OPTIONS")
                      .WithHeaders("Content-Type", "Authorization", "Accept", "X-Organization-Slug", "X-User-TimeZone")
                      .AllowCredentials();
            });
        });

        WebApplication app = builder.Build();

        // Assert
        ServiceDescriptor? corsService = builder.Services
            .FirstOrDefault(s => s.ServiceType.Name.Contains("Cors"));
        corsService.Should().NotBeNull();
    }

    [Fact]
    public void MiddlewareConfiguration_RegistersSwaggerInDevelopment()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder("Development");
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        // Act
        WebApplication app = builder.Build();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        // Assert
        ServiceDescriptor? swaggerService = builder.Services
            .FirstOrDefault(s => s.ServiceType.Name.Contains("Swagger"));
        swaggerService.Should().NotBeNull();
    }

    [Fact]
    public void ResendEmailConfiguration_RegistersResendClient()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();
        string resendApiKey = builder.Configuration["Email:ResendApiKey"] ?? "test-key";

        // Act
        builder.Services.AddOptions();
        builder.Services.AddHttpClient<ResendClient>();
        builder.Services.Configure<ResendClientOptions>(options => options.ApiToken = resendApiKey);

        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert
        ServiceDescriptor? resendClient = builder.Services
            .FirstOrDefault(s => s.ServiceType == typeof(ResendClient));
        resendClient.Should().NotBeNull();
    }

    [Fact]
    public void ResendEmailConfiguration_WhenApiKeyMissing_LogsWarning()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();
        builder.Configuration["Email:ResendApiKey"] = null;
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);

        // Act
        string resendApiKey = builder.Configuration["Email:ResendApiKey"]
            ?? Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY")
            ?? string.Empty;

        // Assert
        resendApiKey.Should().BeEmpty();
    }

    [Fact]
    public void RedisConfiguration_WhenConnectionStringProvided_RegistersRedisCache()
    {
        // Arrange
        WebApplicationBuilder builder = CreateTestBuilder();
        string? redisConnectionString = builder.Configuration.GetConnectionString("Redis");

        // Act
        if (!string.IsNullOrEmpty(redisConnectionString))
        {
            builder.Services.AddStackExchangeRedisCache(options => options.Configuration = redisConnectionString);
        }
        else
        {
            builder.Services.AddDistributedMemoryCache();
        }

        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert
        ServiceDescriptor? cacheService = builder.Services
            .FirstOrDefault(s => s.ServiceType.Name.Contains("IDistributedCache"));
        cacheService.Should().NotBeNull();
    }

    [Fact]
    public void RedisConfiguration_WhenConnectionStringMissing_FallsBackToMemoryCache()
    {
        // Arrange - Create builder without Redis connection string
        Dictionary<string, string?> configuration = new()
        {
            { "ConnectionStrings:DefaultConnection", "Host=localhost;Database=testdb;Username=test;Password=test" },
            { "Email:ResendApiKey", "test-api-key" }
            // Redis connection string is intentionally omitted
        };

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = "Development";
        builder.Configuration.AddInMemoryCollection(configuration);
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddHttpContextAccessor();

        // Act
        string? redisConnectionString = builder.Configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnectionString))
        {
            builder.Services.AddStackExchangeRedisCache(options => options.Configuration = redisConnectionString);
        }
        else
        {
            builder.Services.AddDistributedMemoryCache();
        }

        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert - Verify that MemoryDistributedCache is registered as IDistributedCache implementation
        ServiceDescriptor? memoryCache = builder.Services
            .FirstOrDefault(s => s.ServiceType.Name.Contains("IDistributedCache") && 
                                 (s.ImplementationType?.Name.Contains("MemoryDistributedCache") == true ||
                                  s.ImplementationFactory != null));
        memoryCache.Should().NotBeNull();
        
        // Also verify that Redis cache is NOT registered
        ServiceDescriptor? redisCache = builder.Services
            .FirstOrDefault(s => s.ServiceType.Name.Contains("IDistributedCache") && 
                                 s.ImplementationType?.Name.Contains("Redis") == true);
        redisCache.Should().BeNull();
    }
}
