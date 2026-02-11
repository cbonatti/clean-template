using MyTemplaceX.Application.Abstractions.Caching;
using System.Collections.Concurrent;

namespace MyTemplaceX.Infrastructure.Caching;

/// <summary>
/// Request-scoped cache implementation that stores values in memory for the duration of a single HTTP request.
/// This helps avoid duplicate database queries when the same data is needed multiple times within one request.
/// </summary>
public class RequestCache : IRequestCache
{
    private readonly ConcurrentDictionary<string, object?> _cache = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    /// <inheritdoc />
    public T GetOrSet<T>(string key, Func<T> factory)
    {
        if (_cache.TryGetValue(key, out object? cached))
        {
            return cached is T typedValue ? typedValue : default!;
        }

        T value = factory();
        _cache.TryAdd(key, value);
        return value;
    }

    /// <inheritdoc />
    public async Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory)
    {
        // Fast path - check if already cached
        if (_cache.TryGetValue(key, out object? cached))
        {
            return cached is T typedValue ? typedValue : default!;
        }

        // Get or create a lock for this specific key to prevent duplicate factory calls
        SemaphoreSlim keyLock = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));

        await keyLock.WaitAsync();
        try
        {
            // Double-check after acquiring lock
            if (_cache.TryGetValue(key, out cached))
            {
                return cached is T typedValue ? typedValue : default!;
            }

            T value = await factory();
            _cache.TryAdd(key, value);
            return value;
        }
        finally
        {
            keyLock.Release();
        }
    }

    /// <inheritdoc />
    public bool TryGet<T>(string key, out T? value)
    {
        if (!_cache.TryGetValue(key, out object? cached))
        {
            value = default;
            return false;
        }
        if (cached is T typedValue)
        {
            value = typedValue;
            return true;
        }
        // Key exists but stored value is null (null is T fails in pattern match for reference types)
        if (cached == null)
        {
            value = default;
            return true;
        }
        value = default;
        return false;
    }

    /// <inheritdoc />
    public void Set<T>(string key, T value)
    {
        _cache[key] = value;
    }

    /// <inheritdoc />
    public void Remove(string key)
    {
        _cache.TryRemove(key, out _);
        if (_locks.TryRemove(key, out SemaphoreSlim? semaphore))
        {
            semaphore.Dispose();
        }
    }
}