using FluentAssertions;
using MyTemplateX.API.Bootstrap;
using MyTemplateX.Application.Abstractions.Persistence;
using MyTemplateX.Application.Abstractions.Security;
using MyTemplateX.Application.Services.Organizations;
using Microsoft.Extensions.DependencyInjection;

namespace MyTemplateX.API.Tests.Bootstrap;

public class ApiServiceExtensionsTests
{
    [Fact]
    public void AddApiServices_WhenServicesIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        IServiceCollection? services = null;

        // Act
        Action act = () => ApiServiceExtensions.AddApiServices(services!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("services");
    }

    [Fact]
    public void AddApiServices_RegistersKeyServices()
    {
        // Arrange
        IServiceCollection services = new ServiceCollection();

        // Act - AddApiServices also registers SqlMapper type handler; call once per test run
        IServiceCollection result = ApiServiceExtensions.AddApiServices(services);

        // Assert
        result.Should().BeSameAs(services);
        services.Should().Contain(s => s.ServiceType == typeof(IUserContext));
        services.Should().Contain(s => s.ServiceType == typeof(IOrganizationRepository));
        services.Should().Contain(s => s.ServiceType == typeof(IOrganizationService));
        services.Should().Contain(s => s.ServiceType == typeof(IRequestCache));
    }
}