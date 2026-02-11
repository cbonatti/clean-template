namespace MyTemplaceX.Application.Abstractions.Caching;

/// <summary>
/// Request-scoped cache service to avoid duplicate database queries within the same HTTP request.
/// This cache lives only for the duration of a single request and is not persisted.
/// </summary>
public interface IRequestCache
{
    /// <summary>
    /// Gets a value from the request cache, or creates and stores it using the factory if not present.
    /// </summary>
    /// <typeparam name="T">The type of value to cache.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <param name="factory">Factory function to create the value if not cached.</param>
    /// <returns>The cached or newly created value.</returns>
    T GetOrSet<T>(string key, Func<T> factory);

    /// <summary>
    /// Gets a value from the request cache, or creates and stores it using the async factory if not present.
    /// </summary>
    /// <typeparam name="T">The type of value to cache.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <param name="factory">Async factory function to create the value if not cached.</param>
    /// <returns>The cached or newly created value.</returns>
    Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory);

    /// <summary>
    /// Tries to get a value from the request cache.
    /// </summary>
    /// <typeparam name="T">The type of value.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <param name="value">The cached value, if found.</param>
    /// <returns>True if the value was found in cache.</returns>
    bool TryGet<T>(string key, out T? value);

    /// <summary>
    /// Sets a value in the request cache.
    /// </summary>
    /// <typeparam name="T">The type of value.</typeparam>
    /// <param name="key">The cache key.</param>
    /// <param name="value">The value to cache.</param>
    void Set<T>(string key, T value);

    /// <summary>
    /// Removes a value from the request cache.
    /// </summary>
    /// <param name="key">The cache key to remove.</param>
    void Remove(string key);
}
