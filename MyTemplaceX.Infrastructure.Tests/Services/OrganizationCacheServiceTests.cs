using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.Infrastructure.Tests.Services;

public class OrganizationCacheServiceTests
{
    private readonly Mock<IDistributedCache> _mockCache;
    private readonly Mock<ILogger<OrganizationCacheService>> _mockLogger;
    private readonly OrganizationCacheService _service;

    public OrganizationCacheServiceTests()
    {
        _mockCache = new Mock<IDistributedCache>();
        _mockLogger = new Mock<ILogger<OrganizationCacheService>>();
        _service = new OrganizationCacheService(_mockCache.Object, _mockLogger.Object);
    }

    #region GetUserOrganizationsAsync Tests

    [Fact]
    public async Task GetUserOrganizationsAsync_WhenCacheHit_ReturnsCachedValue()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        List<Organization> organizations = new()
        {
            new Organization
            {
                Id = Guid.NewGuid(),
                Name = "Test Organization",
                Slug = "test-org",
                Email = "test@example.com"
            }
        };
        string json = System.Text.Json.JsonSerializer.Serialize(organizations);
        byte[] cachedBytes = Encoding.UTF8.GetBytes(json);

        _mockCache.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedBytes);

        // Act
        List<Organization>? result = await _service.GetUserOrganizationsAsync(userId);

        // Assert
        result.Should().NotBeNull();
        result!.Should().HaveCount(1);
        result[0].Name.Should().Be("Test Organization");
        result[0].Slug.Should().Be("test-org");
    }

    [Fact]
    public async Task GetUserOrganizationsAsync_WhenCacheMiss_ReturnsNull()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockCache.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        // Act
        List<Organization>? result = await _service.GetUserOrganizationsAsync(userId);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region SetUserOrganizationsAsync Tests

    [Fact]
    public async Task SetUserOrganizationsAsync_SetsValueInCache()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        List<Organization> organizations = new()
        {
            new Organization
            {
                Id = Guid.NewGuid(),
                Name = "Test Organization",
                Slug = "test-org",
                Email = "test@example.com"
            }
        };
        string expectedJson = System.Text.Json.JsonSerializer.Serialize(organizations);

        // Act
        await _service.SetUserOrganizationsAsync(userId, organizations);

        // Assert
        _mockCache.Verify(c => c.SetAsync(
            It.IsAny<string>(),
            It.Is<byte[]>(bytes => Encoding.UTF8.GetString(bytes) == expectedJson),
            It.IsAny<DistributedCacheEntryOptions>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region InvalidateUserOrganizationsAsync Tests

    [Fact]
    public async Task InvalidateUserOrganizationsAsync_RemovesFromCache()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        await _service.InvalidateUserOrganizationsAsync(userId);

        // Assert
        _mockCache.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}
