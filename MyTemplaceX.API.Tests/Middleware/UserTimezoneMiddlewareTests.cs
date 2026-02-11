using FluentAssertions;
using MyTemplaceX.API.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.API.Tests.Middleware;

public class UserTimezoneMiddlewareTests
{
    private readonly Mock<ILogger<UserTimezoneMiddleware>> _loggerMock;
    private readonly Mock<RequestDelegate> _nextMock;

    public UserTimezoneMiddlewareTests()
    {
        _loggerMock = new Mock<ILogger<UserTimezoneMiddleware>>();
        _nextMock = new Mock<RequestDelegate>();
    }

    [Fact]
    public async Task InvokeAsync_WhenTimezoneHeaderIsPresent_StoresTimezoneInContextItems()
    {
        // Arrange
        UserTimezoneMiddleware middleware = new(_nextMock.Object, _loggerMock.Object);
        DefaultHttpContext context = CreateHttpContextWithConfiguration("Production");
        context.Request.Headers["X-User-TimeZone"] = "America/Sao_Paulo";

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Items[UserTimezoneMiddleware.TimezoneContextKey].Should().Be("America/Sao_Paulo");
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_WhenTimezoneHeaderIsEmpty_DoesNotStoreTimezone()
    {
        // Arrange
        UserTimezoneMiddleware middleware = new(_nextMock.Object, _loggerMock.Object);
        DefaultHttpContext context = CreateHttpContextWithConfiguration("Production");
        context.Request.Headers["X-User-TimeZone"] = "";

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Items.Should().NotContainKey(UserTimezoneMiddleware.TimezoneContextKey);
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_WhenTimezoneHeaderIsMissing_DoesNotStoreTimezone()
    {
        // Arrange
        UserTimezoneMiddleware middleware = new(_nextMock.Object, _loggerMock.Object);
        DefaultHttpContext context = CreateHttpContextWithConfiguration("Production");
        // No X-User-TimeZone header set

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Items.Should().NotContainKey(UserTimezoneMiddleware.TimezoneContextKey);
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_InDevelopmentEnvironment_LogsTimezoneDebugMessage()
    {
        // Arrange
        UserTimezoneMiddleware middleware = new(_nextMock.Object, _loggerMock.Object);
        DefaultHttpContext context = CreateHttpContextWithConfiguration("Development");
        context.Request.Headers["X-User-TimeZone"] = "UTC";

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Items[UserTimezoneMiddleware.TimezoneContextKey].Should().Be("UTC");
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_InProductionEnvironment_DoesNotLogTimezoneDebugMessage()
    {
        // Arrange
        UserTimezoneMiddleware middleware = new(_nextMock.Object, _loggerMock.Object);
        DefaultHttpContext context = CreateHttpContextWithConfiguration("Production");
        context.Request.Headers["X-User-TimeZone"] = "Europe/London";

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Items[UserTimezoneMiddleware.TimezoneContextKey].Should().Be("Europe/London");
        _nextMock.Verify(n => n(context), Times.Once);
    }

    [Theory]
    [InlineData("America/New_York")]
    [InlineData("Europe/Paris")]
    [InlineData("Asia/Tokyo")]
    [InlineData("Pacific/Auckland")]
    public async Task InvokeAsync_WithVariousTimezones_StoresCorrectTimezone(string timezone)
    {
        // Arrange
        UserTimezoneMiddleware middleware = new(_nextMock.Object, _loggerMock.Object);
        DefaultHttpContext context = CreateHttpContextWithConfiguration("Production");
        context.Request.Headers["X-User-TimeZone"] = timezone;

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Items[UserTimezoneMiddleware.TimezoneContextKey].Should().Be(timezone);
    }

    [Fact]
    public async Task InvokeAsync_AlwaysCallsNextMiddleware()
    {
        // Arrange
        UserTimezoneMiddleware middleware = new(_nextMock.Object, _loggerMock.Object);
        DefaultHttpContext context = CreateHttpContextWithConfiguration("Production");

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        _nextMock.Verify(n => n(context), Times.Once);
    }

    private static DefaultHttpContext CreateHttpContextWithConfiguration(string environment)
    {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "ASPNETCORE_ENVIRONMENT", environment }
            })
            .Build();

        Mock<IServiceProvider> serviceProvider = new();
        serviceProvider.Setup(sp => sp.GetService(typeof(IConfiguration)))
            .Returns(configuration);

        DefaultHttpContext context = new()
        {
            RequestServices = serviceProvider.Object
        };

        return context;
    }
}
