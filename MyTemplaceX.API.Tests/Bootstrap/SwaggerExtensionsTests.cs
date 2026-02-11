using FluentAssertions;
using MyTemplaceX.API.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace MyTemplaceX.API.Tests.Bootstrap;

public class SwaggerExtensionsTests
{
    [Fact]
    public void AddSwagger_WhenBuilderNull_ThrowsArgumentNullException()
    {
        WebApplicationBuilder? builder = null;

        Action act = () => SwaggerExtensions.AddSwagger(builder!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("builder");
    }

    [Fact]
    public void AddSwagger_WhenCalled_ReturnsSameBuilder()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();

        WebApplicationBuilder result = SwaggerExtensions.AddSwagger(builder);

        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddSwagger_WhenCalled_DoesNotThrow()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();

        Action act = () => SwaggerExtensions.AddSwagger(builder);

        act.Should().NotThrow();
    }
}
