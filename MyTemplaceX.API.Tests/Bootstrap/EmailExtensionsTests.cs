using FluentAssertions;
using MyTemplaceX.API.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MyTemplaceX.API.Tests.Bootstrap;

public class EmailExtensionsTests : IDisposable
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
    public void AddEmail_WhenBuilderIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        WebApplicationBuilder? builder = null;

        // Act
        Action act = () => EmailExtensions.AddEmail(builder!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("builder");
    }

    [Fact]
    public void AddEmail_RegistersEmailServices()
    {
        // Arrange
        Dictionary<string, string?> config = new()
        {
            { "Email:ResendApiKey", "re_test-key-12345" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);

        // Act
        WebApplicationBuilder result = EmailExtensions.AddEmail(builder);
        WebApplication app = result.Build();
        _apps.Add(app);

        // Assert
        result.Should().BeSameAs(builder);
        builder.Services.Should().Contain(s => s.ServiceType == typeof(IEmailSender));
        ServiceDescriptor? resend = builder.Services
            .FirstOrDefault(s => s.ServiceType == typeof(Resend.IResend));
        resend.Should().NotBeNull();
        resend!.Lifetime.Should().Be(Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddEmail_WhenApiKeyFromConfig_RegistersResendClient()
    {
        // Arrange
        Dictionary<string, string?> config = new()
        {
            { "Email:ResendApiKey", "re_config-key" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);

        // Act
        EmailExtensions.AddEmail(builder);
        WebApplication app = builder.Build();
        _apps.Add(app);

        // Assert
        builder.Services.Should().Contain(s => s.ServiceType == typeof(Resend.IResend));
    }

    [Fact]
    public void AddEmail_ReturnsSameBuilder()
    {
        // Arrange
        WebApplicationBuilder builder = CreateBuilder(new Dictionary<string, string?>
        {
            { "Email:ResendApiKey", "re_key" },
        });

        // Act
        WebApplicationBuilder result = EmailExtensions.AddEmail(builder);

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddEmail_WhenApiKeyFromEnvVar_RegistersResendClient()
    {
        // Arrange - Config empty, env var set
        string originalEnv = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY") ?? string.Empty;
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", "re_env_key_12345");
        WebApplicationBuilder builder = CreateBuilder(new Dictionary<string, string?>());

        try
        {
            // Act
            EmailExtensions.AddEmail(builder);
            WebApplication app = builder.Build();
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();

            // Assert
            builder.Services.Should().Contain(s => s.ServiceType == typeof(Resend.IResend));
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", string.IsNullOrEmpty(originalEnv) ? null : originalEnv);
        }
    }

    [Fact]
    public void AddEmail_WhenApiKeyEmpty_StillRegistersServices()
    {
        // Arrange - No config, no env var
        string originalEnv = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY") ?? string.Empty;
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);
        WebApplicationBuilder builder = CreateBuilder(new Dictionary<string, string?>());

        try
        {
            // Act
            WebApplicationBuilder result = EmailExtensions.AddEmail(builder);
            WebApplication app = result.Build();
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();

            // Assert - Services still registered with empty key
            result.Should().BeSameAs(builder);
            builder.Services.Should().Contain(s => s.ServiceType == typeof(IEmailSender));
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", string.IsNullOrEmpty(originalEnv) ? null : originalEnv);
        }
    }

    [Fact]
    public void AddEmail_WhenApiKeyLongerThan10Chars_RegistersSuccessfully()
    {
        // Arrange - Key > 10 chars exercises key prefix branch in logging
        Dictionary<string, string?> config = new()
        {
            { "Email:ResendApiKey", "re_very_long_key_1234567890" },
        };
        WebApplicationBuilder builder = CreateBuilder(config);

        // Act
        WebApplicationBuilder result = EmailExtensions.AddEmail(builder);
        WebApplication app = result.Build();
        app.DisposeAsync().AsTask().GetAwaiter().GetResult();

        // Assert
        result.Should().BeSameAs(builder);
        builder.Services.Should().Contain(s => s.ServiceType == typeof(Resend.IResend));
    }
}
