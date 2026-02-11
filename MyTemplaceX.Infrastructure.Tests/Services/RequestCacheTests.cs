using FluentAssertions;

namespace MyTemplaceX.Infrastructure.Tests.Services;

public class RequestCacheTests
{
    private readonly RequestCache _cache = new();

    #region GetOrSet

    [Fact]
    public void GetOrSet_WhenKeyMissing_CallsFactoryAndStoresValue()
    {
        // Arrange
        string key = "key1";
        int expected = 42;
        int factoryCalls = 0;

        // Act
        int result = _cache.GetOrSet(key, () => { factoryCalls++; return expected; });

        // Assert
        result.Should().Be(expected);
        factoryCalls.Should().Be(1);
        bool found = _cache.TryGet(key, out int? cached);
        found.Should().BeTrue();
        cached.Should().Be(expected);
    }

    [Fact]
    public void GetOrSet_WhenKeyExists_ReturnsCachedValueAndDoesNotCallFactory()
    {
        // Arrange
        string key = "key2";
        _cache.Set(key, 100);
        int factoryCalls = 0;

        // Act
        int result = _cache.GetOrSet(key, () => { factoryCalls++; return 999; });

        // Assert
        result.Should().Be(100);
        factoryCalls.Should().Be(0);
    }

    [Fact]
    public void GetOrSet_WhenCachedValueIsWrongType_ReturnsDefaultAndDoesNotCallFactory()
    {
        // Arrange - store a string under key, then request as int
        string key = "key3";
        _cache.Set(key, "not-an-int");
        int factoryCalls = 0;

        // Act
        int result = _cache.GetOrSet<int>(key, () => { factoryCalls++; return 42; });

        // Assert - implementation returns default for wrong type, factory not called
        result.Should().Be(0);
        factoryCalls.Should().Be(0);
    }

    [Fact]
    public void GetOrSet_WhenFactoryReturnsDefault_StoresDefault()
    {
        // Arrange
        string key = "key4a";
        int factoryCalls = 0;

        // Act
        int result = _cache.GetOrSet<int>(key, () => { factoryCalls++; return default; });

        // Assert
        result.Should().Be(0);
        factoryCalls.Should().Be(1);
    }

    [Fact]
    public void GetOrSet_WhenFactoryThrows_PropagatesException()
    {
        // Arrange
        string key = "key4";

        // Act
        Action act = () => _cache.GetOrSet<int>(key, () => throw new InvalidOperationException("factory failed"));

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("factory failed");
    }

    [Fact]
    public void GetOrSet_WhenKeyRemovedAfterSet_CanBeReplaced()
    {
        // Arrange
        string key = "key5";
        _cache.Set(key, 1);
        _cache.Remove(key);

        // Act
        int result = _cache.GetOrSet(key, () => 2);

        // Assert
        result.Should().Be(2);
        bool found = _cache.TryGet(key, out int? v);
        found.Should().BeTrue();
        v.Should().Be(2);
    }

    #endregion

    #region GetOrSetAsync

    [Fact]
    public async Task GetOrSetAsync_WhenKeyMissing_CallsFactoryAndStoresValue()
    {
        // Arrange
        string key = "akey1";
        int expected = 100;
        int factoryCalls = 0;

        // Act
        int result = await _cache.GetOrSetAsync(key, async () => { factoryCalls++; await Task.Yield(); return expected; });

        // Assert
        result.Should().Be(expected);
        factoryCalls.Should().Be(1);
        bool found = _cache.TryGet(key, out int? cached);
        found.Should().BeTrue();
        cached.Should().Be(expected);
    }

    [Fact]
    public async Task GetOrSetAsync_WhenKeyExists_ReturnsCachedValueAndDoesNotCallFactory()
    {
        // Arrange
        string key = "akey2";
        _cache.Set(key, 200);
        int factoryCalls = 0;

        // Act
        int result = await _cache.GetOrSetAsync(key, async () => { factoryCalls++; await Task.Yield(); return 999; });

        // Assert
        result.Should().Be(200);
        factoryCalls.Should().Be(0);
    }

    [Fact]
    public async Task GetOrSetAsync_WhenCachedValueIsWrongType_ReturnsDefaultAndDoesNotCallFactory()
    {
        // Arrange
        string key = "akey3";
        _cache.Set(key, "string");
        int factoryCalls = 0;

        // Act
        int result = await _cache.GetOrSetAsync<int>(key, async () => { factoryCalls++; await Task.Yield(); return 42; });

        // Assert
        result.Should().Be(0);
        factoryCalls.Should().Be(0);
    }

    [Fact]
    public async Task GetOrSetAsync_WhenFactoryThrows_PropagatesExceptionAndReleasesLock()
    {
        // Arrange
        string key = "akey4";

        // Act - first call throws
        Func<Task> act1 = () => _cache.GetOrSetAsync<int>(key, () => throw new InvalidOperationException("async factory failed"));
        await act1.Should().ThrowAsync<InvalidOperationException>().WithMessage("async factory failed");

        // Second call after failure should be able to acquire lock and call factory (no deadlock)
        int factoryCalls = 0;
        int result = await _cache.GetOrSetAsync(key, async () => { factoryCalls++; await Task.Yield(); return 7; });

        // Assert
        result.Should().Be(7);
        factoryCalls.Should().Be(1);
    }

    [Fact]
    public async Task GetOrSetAsync_ConcurrentCallsForSameKey_OnlyInvokeFactoryOnce()
    {
        // Arrange
        string key = "akey5";
        int factoryCalls = 0;
        TaskCompletionSource<bool> tcs = new();

        // Act - start multiple callers; factory signals when it runs and waits
        Task<int>[] tasks = Enumerable.Range(0, 5)
            .Select(_ => _cache.GetOrSetAsync(key, async () =>
            {
                Interlocked.Increment(ref factoryCalls);
                await tcs.Task;
                return 123;
            }))
            .ToArray();

        tcs.SetResult(true);
        int[] results = await Task.WhenAll(tasks);

        // Assert
        results.Should().OnlyContain(x => x == 123);
        factoryCalls.Should().Be(1);
    }

    #endregion

    #region TryGet

    [Fact]
    public void TryGet_WhenKeyExistsAndTypeMatches_ReturnsTrueAndValue()
    {
        // Arrange
        string key = "tkey1";
        string expected = "value";
        _cache.Set(key, expected);

        // Act
        bool found = _cache.TryGet(key, out string? value);

        // Assert
        found.Should().BeTrue();
        value.Should().Be(expected);
    }

    [Fact]
    public void TryGet_WhenKeyMissing_ReturnsFalseAndDefault()
    {
        // Arrange
        string key = "tkey2";

        // Act
        bool found = _cache.TryGet<string>(key, out string? value);

        // Assert
        found.Should().BeFalse();
        value.Should().BeNull();
    }

    [Fact]
    public void TryGet_WhenKeyExistsButWrongType_ReturnsFalseAndDefault()
    {
        // Arrange
        string key = "tkey3";
        _cache.Set(key, 42);

        // Act
        bool found = _cache.TryGet<string>(key, out string? value);

        // Assert
        found.Should().BeFalse();
        value.Should().BeNull();
    }

    #endregion

    #region Set

    [Fact]
    public void Set_StoresValue_AndGetOrSetReturnsIt()
    {
        // Arrange
        string key = "skey1";
        List<int> value = new() { 1, 2, 3 };

        // Act
        _cache.Set(key, value);
        bool found = _cache.TryGet(key, out List<int>? outValue);

        // Assert
        found.Should().BeTrue();
        outValue.Should().NotBeNull();
        outValue!.Should().BeSameAs(value);
    }

    [Fact]
    public void Set_OverwritesExistingValue()
    {
        // Arrange
        string key = "skey2";
        _cache.Set(key, "old");

        // Act
        _cache.Set(key, "new");
        _cache.TryGet(key, out string? v);

        // Assert
        v.Should().Be("new");
    }

    [Fact]
    public void Set_AllowsNullValue()
    {
        // Arrange
        string key = "skey3";

        // Act
        _cache.Set<string>(key, null!);
        bool found = _cache.TryGet<string>(key, out string? outValue);

        // Assert - implementation stores object? so null is stored
        found.Should().BeTrue();
        outValue.Should().BeNull();
    }

    #endregion

    #region Remove

    [Fact]
    public void Remove_WhenKeyExists_RemovesValue()
    {
        // Arrange
        string key = "rkey1";
        _cache.Set(key, 1);

        // Act
        _cache.Remove(key);

        // Assert
        _cache.TryGet<int>(key, out _).Should().BeFalse();
    }

    [Fact]
    public void Remove_WhenKeyMissing_DoesNotThrow()
    {
        // Act
        Action act = () => _cache.Remove("nonexistent");

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public async Task Remove_AfterGetOrSetAsync_DisposesSemaphoreSoKeyCanBeReused()
    {
        // Arrange
        string key = "rkey2";
        await _cache.GetOrSetAsync(key, () => Task.FromResult(1));

        // Act
        _cache.Remove(key);
        int result = await _cache.GetOrSetAsync(key, () => Task.FromResult(2));

        // Assert - no deadlock, new value stored
        result.Should().Be(2);
    }

    #endregion

    #region RequestCacheKeys

    [Fact]
    public void RequestCacheKeys_UserMemberships_ReturnsExpectedFormat()
    {
        Guid userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        string key = RequestCacheKeys.UserMemberships(userId);
        key.Should().Be("req:memberships:11111111-1111-1111-1111-111111111111");
    }

    [Fact]
    public void RequestCacheKeys_UserOrganizationIds_ReturnsExpectedFormat()
    {
        Guid userId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        string key = RequestCacheKeys.UserOrganizationIds(userId);
        key.Should().Be("req:orgIds:22222222-2222-2222-2222-222222222222");
    }

    [Fact]
    public void RequestCacheKeys_IsMember_IncludesUserIdAndOrganizationId()
    {
        Guid userId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid orgId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        string key = RequestCacheKeys.IsMember(userId, orgId);
        key.Should().Contain("req:isMember:");
        key.Should().Contain(userId.ToString());
        key.Should().Contain(orgId.ToString());
    }

    #endregion
}
