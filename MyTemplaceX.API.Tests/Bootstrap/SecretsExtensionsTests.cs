using FluentAssertions;
using MyTemplaceX.API.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MyTemplaceX.API.Tests.Bootstrap;

public class SecretsExtensionsTests
{
    private static WebApplicationBuilder CreateBuilder(string environment = "Development", Dictionary<string, string?>? config = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = environment;
        builder.Configuration.AddInMemoryCollection(config ?? new Dictionary<string, string?>());
        builder.Services.AddControllers();
        return builder;
    }

    [Fact]
    public void UseSecrets_WhenBuilderIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        WebApplicationBuilder? builder = null;

        // Act
        Action act = () => SecretsExtensions.UseSecrets(builder!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("builder");
    }

    [Fact]
    public void UseSecrets_WhenDevelopment_ReturnsBuilderWithoutKeyVault()
    {
        // Arrange - Development does not add Key Vault
        WebApplicationBuilder builder = CreateBuilder("Development", new Dictionary<string, string?>
        {
            { "KeyVault:VaultUrl", "https://test.vault.azure.net/" },
        });

        // Act
        WebApplicationBuilder result = SecretsExtensions.UseSecrets(builder);

        // Assert
        result.Should().BeSameAs(builder);
        // In Development, Key Vault is not added so we just return
    }

    [Fact]
    public void UseSecrets_WhenProductionWithoutKeyVaultUrl_ReturnsBuilder()
    {
        // Arrange - Production but no Key Vault URL
        WebApplicationBuilder builder = CreateBuilder("Production", new Dictionary<string, string?>());

        // Act
        WebApplicationBuilder result = SecretsExtensions.UseSecrets(builder);

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void UseSecrets_ReturnsSameBuilder()
    {
        // Arrange
        WebApplicationBuilder builder = CreateBuilder("Staging");

        // Act
        WebApplicationBuilder result = SecretsExtensions.UseSecrets(builder);

        // Assert
        result.Should().BeSameAs(builder);
    }

}
