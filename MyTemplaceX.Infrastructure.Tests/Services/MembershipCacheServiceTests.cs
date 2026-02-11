using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.Infrastructure.Tests.Services;

public class MembershipCacheServiceTests
{
    private readonly Mock<IDistributedCache> _mockCache;
    private readonly Mock<ILogger<MembershipCacheService>> _mockLogger;
    private readonly MembershipCacheService _service;

    public MembershipCacheServiceTests()
    {
        _mockCache = new Mock<IDistributedCache>();
        _mockLogger = new Mock<ILogger<MembershipCacheService>>();
        _service = new MembershipCacheService(_mockCache.Object, _mockLogger.Object);
    }

    #region GetIsMemberAsync Tests

    [Fact]
    public async Task GetIsMemberAsync_WhenCacheHit_ReturnsCachedValue()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        byte[] cachedBytes = System.Text.Encoding.UTF8.GetBytes("True");

        _mockCache.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedBytes);

        // Act
        bool? result = await _service.GetIsMemberAsync(userId, organizationId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task GetIsMemberAsync_WhenCacheMiss_ReturnsNull()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockCache.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        // Act
        bool? result = await _service.GetIsMemberAsync(userId, organizationId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetIsMemberAsync_WhenCacheThrows_ReturnsNull()
    {
        // Arrange - BaseCacheService catches non-timeout exception and returns null
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockCache.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis connection failed"));

        // Act
        bool? result = await _service.GetIsMemberAsync(userId, organizationId);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region SetIsMemberAsync Tests

    [Fact]
    public async Task SetIsMemberAsync_SetsValueInCache()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();

        // Act
        await _service.SetIsMemberAsync(userId, organizationId, true);

        // Assert
        _mockCache.Verify(c => c.SetAsync(
            It.IsAny<string>(),
            It.Is<byte[]>(bytes => System.Text.Encoding.UTF8.GetString(bytes) == "True"),
            It.IsAny<DistributedCacheEntryOptions>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetIsMemberAsync_WhenCacheThrows_DoesNotThrow()
    {
        // Arrange - BaseCacheService catches exception and continues without cache
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockCache.Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis write failed"));

        // Act
        Func<Task> act = () => _service.SetIsMemberAsync(userId, organizationId, true);

        // Assert
        await act.Should().NotThrowAsync();
    }

    #endregion

    #region InvalidateIsMemberAsync Tests

    [Fact]
    public async Task InvalidateIsMemberAsync_RemovesFromCache()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();

        // Act
        await _service.InvalidateIsMemberAsync(userId, organizationId);

        // Assert
        _mockCache.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InvalidateIsMemberAsync_WhenCacheThrows_DoesNotThrow()
    {
        // Arrange - BaseCacheService catches exception and continues
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockCache.Setup(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis delete failed"));

        // Act
        Func<Task> act = () => _service.InvalidateIsMemberAsync(userId, organizationId);

        // Assert
        await act.Should().NotThrowAsync();
    }

    #endregion

    #region InvalidateUserMembershipCachesAsync Tests

    [Fact]
    public async Task InvalidateUserMembershipCachesAsync_RemovesAllRelatedCaches()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();

        // Act
        await _service.InvalidateUserMembershipCachesAsync(userId, organizationId);

        // Assert
        _mockCache.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.AtLeast(2));
    }

    #endregion
}
