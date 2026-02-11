using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Text.Json;

namespace MyTemplaceX.Infrastructure.Caching;

/// <summary>
/// Base class for cache services providing generic helpers for distributed cache operations.
/// </summary>
public abstract partial class BaseCacheService
{
    #region LoggerMessage Definitions

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to get cache for {Context}, falling back to database")]
    protected partial void LogCacheGetFailed(Exception ex, string context);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to parse cached {Context}, falling back to database")]
    protected partial void LogCacheParseFailed(Exception ex, string context);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to set cache for {Context}, continuing without cache")]
    protected partial void LogCacheSetFailed(Exception ex, string context);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to invalidate cache for {Context}")]
    protected partial void LogCacheInvalidateFailed(Exception ex, string context);

    #endregion LoggerMessage Definitions

    #region Constants and Fields

    protected const int CacheDays = 1;
    protected static readonly TimeSpan CacheTimeout = TimeSpan.FromSeconds(1);
    protected static readonly DistributedCacheEntryOptions DefaultCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(CacheDays)
    };

    private readonly IDistributedCache _cache;
    private readonly ILogger _logger;

    /// <summary>
    /// Gets the distributed cache instance for derived classes.
    /// </summary>
    protected IDistributedCache Cache => _cache;

    /// <summary>
    /// Gets the logger instance for derived classes.
    /// </summary>
    protected ILogger Logger => _logger;

    #endregion Constants and Fields

    #region Constructor

    protected BaseCacheService(IDistributedCache cache, ILogger logger)
    {
        _cache = cache;
        _logger = logger;
    }

    #endregion Constructor

    #region Generic Cache Helpers

    /// <summary>
    /// Gets a value from cache safely with timeout handling.
    /// </summary>
    /// <typeparam name="T">The type to deserialize the cached value to.</typeparam>
    /// <param name="cacheKey">The cache key to retrieve.</param>
    /// <param name="errorContext">Context description for error logging.</param>
    /// <param name="cancellationToken">Cancellation token from the caller.</param>
    /// <returns>The cached value or null if not found or on error.</returns>
    protected async Task<T?> GetFromCacheAsync<T>(string cacheKey, string errorContext, CancellationToken cancellationToken = default) where T : class
    {
        string? cachedValue = null;

        try
        {
            using CancellationTokenSource linkedCts = CreateLinkedTimeoutToken(cancellationToken);
            cachedValue = await _cache.GetStringAsync(cacheKey, linkedCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Internal timeout - continue without cache silently
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            if (!IsTimeoutException(ex))
            {
                LogCacheGetFailed(ex, errorContext);
            }
        }

        if (cachedValue != null)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(cachedValue);
            }
            catch (Exception ex)
            {
                LogCacheParseFailed(ex, errorContext);
            }
        }

        return null;
    }

    /// <summary>
    /// Gets a string value from cache safely with timeout handling.
    /// </summary>
    /// <param name="cacheKey">The cache key to retrieve.</param>
    /// <param name="errorContext">Context description for error logging.</param>
    /// <param name="cancellationToken">Cancellation token from the caller.</param>
    /// <returns>The cached string or null if not found or on error.</returns>
    protected async Task<string?> GetStringFromCacheAsync(string cacheKey, string errorContext, CancellationToken cancellationToken = default)
    {
        try
        {
            using CancellationTokenSource linkedCts = CreateLinkedTimeoutToken(cancellationToken);
            return await _cache.GetStringAsync(cacheKey, linkedCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Internal timeout - continue without cache silently
            return null;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            if (!IsTimeoutException(ex))
            {
                LogCacheGetFailed(ex, errorContext);
            }
            return null;
        }
    }

    /// <summary>
    /// Sets a value in cache safely with timeout handling.
    /// </summary>
    /// <typeparam name="T">The type of value to serialize and cache.</typeparam>
    /// <param name="cacheKey">The cache key to set.</param>
    /// <param name="value">The value to cache.</param>
    /// <param name="errorContext">Context description for error logging.</param>
    /// <param name="cancellationToken">Cancellation token from the caller.</param>
    protected async Task SetInCacheAsync<T>(string cacheKey, T value, string errorContext, CancellationToken cancellationToken = default)
    {
        try
        {
            string json = JsonSerializer.Serialize(value);
            using CancellationTokenSource linkedCts = CreateLinkedTimeoutToken(cancellationToken);
            await _cache.SetStringAsync(cacheKey, json, DefaultCacheOptions, linkedCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Internal timeout - ignore silently
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            if (!IsTimeoutException(ex))
            {
                LogCacheSetFailed(ex, errorContext);
            }
        }
    }

    /// <summary>
    /// Sets a string value in cache safely with timeout handling.
    /// </summary>
    /// <param name="cacheKey">The cache key to set.</param>
    /// <param name="value">The string value to cache.</param>
    /// <param name="errorContext">Context description for error logging.</param>
    /// <param name="cancellationToken">Cancellation token from the caller.</param>
    protected async Task SetStringInCacheAsync(string cacheKey, string value, string errorContext, CancellationToken cancellationToken = default)
    {
        try
        {
            using CancellationTokenSource linkedCts = CreateLinkedTimeoutToken(cancellationToken);
            await _cache.SetStringAsync(cacheKey, value, DefaultCacheOptions, linkedCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Internal timeout - ignore silently
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            if (!IsTimeoutException(ex))
            {
                LogCacheSetFailed(ex, errorContext);
            }
        }
    }

    /// <summary>
    /// Removes an entry from cache safely with timeout handling.
    /// </summary>
    /// <param name="cacheKey">The cache key to remove.</param>
    /// <param name="errorContext">Context description for error logging.</param>
    /// <param name="cancellationToken">Cancellation token from the caller.</param>
    protected async Task InvalidateCacheAsync(string cacheKey, string errorContext, CancellationToken cancellationToken = default)
    {
        try
        {
            using CancellationTokenSource linkedCts = CreateLinkedTimeoutToken(cancellationToken);
            await _cache.RemoveAsync(cacheKey, linkedCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Internal timeout - ignore silently
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            if (!IsTimeoutException(ex))
            {
                LogCacheInvalidateFailed(ex, errorContext);
            }
        }
    }

    /// <summary>
    /// Creates a linked cancellation token source that combines the caller's token with an internal timeout.
    /// </summary>
    /// <param name="cancellationToken">The caller's cancellation token.</param>
    /// <returns>A linked cancellation token source.</returns>
    protected static CancellationTokenSource CreateLinkedTimeoutToken(CancellationToken cancellationToken)
    {
        CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linkedCts.CancelAfter(CacheTimeout);
        return linkedCts;
    }

    /// <summary>
    /// Checks if the exception is related to a timeout.
    /// </summary>
    /// <param name="ex">The exception to check.</param>
    /// <returns>True if the exception is timeout-related.</returns>
    protected static bool IsTimeoutException(Exception ex)
    {
        return ex is RedisTimeoutException ||
               ex is TimeoutException ||
               ex.InnerException is RedisTimeoutException ||
               ex.InnerException is TimeoutException ||
               ex.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
               ex.Message.Contains("ConnectTimeout", StringComparison.OrdinalIgnoreCase);
    }

    #endregion Generic Cache Helpers
}
