using MyTemplaceX.Application.Abstractions.Auth;
using MyTemplaceX.Application.Abstractions.Persistence;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.IdentityModel.Tokens;

namespace MyTemplaceX.API.Middleware;

public partial class JwtValidationMiddleware(
    RequestDelegate next,
    ILogger<JwtValidationMiddleware> logger,
    IDistributedCache cache)
{
    private const int MembershipCacheMinutes = 240;
    private const int CacheTimeoutSeconds = 1;

    public async Task InvokeAsync(HttpContext context, IJwtTokenValidator jwtTokenValidator)
    {
        ArgumentNullException.ThrowIfNull(context);
        CancellationToken cancellationToken = context.RequestAborted;

        if (IsHealthCheckEndpoint(context) || IsPublicAuthEndpoint(context) || IsPublicInvitationTokenEndpoint(context))
        {
            await next(context);
            return;
        }

        string? token = ExtractBearerToken(context);
        if (token == null)
        {
            await WriteUnauthorizedResponse(context, "Missing or invalid token");
            return;
        }

        try
        {
            await ValidateAndProcessTokenAsync(context, jwtTokenValidator, token, cancellationToken);
        }
        catch (InvalidOperationException)
        {
            LogJwtSecretNotConfigured(logger);
            context.Response.StatusCode = 500;
            await context.Response.WriteAsync("Internal Server Error: JWT configuration missing");
        }
        catch (SecurityTokenExpiredException)
        {
            LogTokenExpired(logger);
            await WriteUnauthorizedResponse(context, "Token expired");
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            LogInvalidSignature(logger);
            await WriteUnauthorizedResponse(context, "Invalid token signature");
        }
        catch (SecurityTokenException ex)
        {
            LogTokenValidationFailed(logger, ex);
            await WriteUnauthorizedResponse(context, "Token validation failed");
        }
        catch (Exception ex)
        {
            LogTokenValidationError(logger, ex);
            await WriteUnauthorizedResponse(context, "Token validation failed");
        }
    }

    private static bool IsHealthCheckEndpoint(HttpContext context)
    {
        string path = context.Request.Path.Value ?? string.Empty;
        return path.StartsWith("/health", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsPublicAuthEndpoint(HttpContext context)
    {
        string path = context.Request.Path.Value ?? string.Empty;
        if (!path.StartsWith("/api/auth", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return path.EndsWith("/login", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith("/register", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith("/logout", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("/forgot-password", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("/reset-password", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("/verify-email", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("/resend-verification", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("/change-email", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// GET /api/invitations/token/{token} is public so the invitation request page can load details before sign-in.
    /// </summary>
    private static bool IsPublicInvitationTokenEndpoint(HttpContext context)
    {
        string path = context.Request.Path.Value ?? string.Empty;
        return context.Request.Method.Equals("GET", StringComparison.OrdinalIgnoreCase) &&
               path.StartsWith("/api/invitations/token/", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// POST /api/invitations/{id}/accept - user may have no org yet (accepting first invite); JWT can have OrganizationId = Guid.Empty.
    /// </summary>
    private static bool IsAcceptInvitationEndpoint(HttpContext context)
    {
        string path = context.Request.Path.Value ?? string.Empty;
        return context.Request.Method.Equals("POST", StringComparison.OrdinalIgnoreCase) &&
               path.Contains("/invitations/", StringComparison.OrdinalIgnoreCase) &&
               path.EndsWith("/accept", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Endpoints that can be accessed with OrganizationId = Guid.Empty (user not yet member of any org).
    /// </summary>
    private static bool IsUserOnlyEndpoint(HttpContext context)
    {
        string path = context.Request.Path.Value ?? string.Empty;

        // GET /api/organizations/my-organizations - list user's organizations
        if (context.Request.Method.Equals("GET", StringComparison.OrdinalIgnoreCase) &&
            path.Equals("/api/organizations/my-organizations", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // GET /api/users/me - get current user profile
        if (context.Request.Method.Equals("GET", StringComparison.OrdinalIgnoreCase) &&
            path.Equals("/api/users/me", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private string? ExtractBearerToken(HttpContext context)
    {
        string? authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            LogMissingAuthHeader(logger, context.Request.Path);
            return null;
        }

        return authHeader[7..].Trim();
    }

    private async Task ValidateAndProcessTokenAsync(HttpContext context, IJwtTokenValidator jwtTokenValidator, string token, CancellationToken cancellationToken)
    {
        JwtClaimsResult? claimsResult = jwtTokenValidator.ValidateAndGetClaims(token);
        if (claimsResult == null)
        {
            await WriteUnauthorizedResponse(context, "Missing or invalid claims");
            return;
        }

        // Skip membership check for endpoints that don't require organization context
        bool skipMembershipCheck = claimsResult.OrganizationId == Guid.Empty &&
            (IsAcceptInvitationEndpoint(context) || IsUserOnlyEndpoint(context));

        if (!skipMembershipCheck)
        {
            bool isMember = await IsUserMemberOfOrganizationAsync(context, claimsResult.UserId, claimsResult.OrganizationId, cancellationToken);
            if (!isMember)
            {
                LogUserNotMember(logger, claimsResult.UserId, claimsResult.OrganizationId);
                context.Response.StatusCode = 403;
                await context.Response.WriteAsync("Forbidden: User is not a member of the organization");
                return;
            }
        }

        SetHttpContextItems(context, claimsResult);
        TrackTokenValidation(context, claimsResult);

        await next(context);
    }

    private static void SetHttpContextItems(HttpContext context, JwtClaimsResult claims)
    {
        context.Items["UserId"] = claims.UserId;
        context.Items["UserName"] = claims.UserName;
        context.Items["OrganizationId"] = claims.OrganizationId;
        context.Items["Role"] = claims.Role;
        context.Items["IsSuperAdmin"] = claims.IsSuperAdmin;
    }

    private void TrackTokenValidation(HttpContext context, JwtClaimsResult claims)
    {
        try
        {
            TelemetryClient? telemetryClient = context.RequestServices.GetService<TelemetryClient>();
            telemetryClient?.TrackEvent("JWT Token Validated", new Dictionary<string, string>
            {
                { "UserId", claims.UserId.ToString() },
                { "OrganizationId", claims.OrganizationId.ToString() },
                { "Path", context.Request.Path },
                { "Method", context.Request.Method }
            });
        }
        catch (Exception ex)
        {
            LogTelemetryFailed(logger, ex);
        }
    }

    private static async Task WriteUnauthorizedResponse(HttpContext context, string message)
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync($"Unauthorized: {message}");
    }

    private async Task<bool> IsUserMemberOfOrganizationAsync(
        HttpContext context,
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        string cacheKey = $"membership:{userId}:{organizationId}";

        bool? cachedResult = await TryGetCachedMembershipAsync(cacheKey, cancellationToken);
        if (cachedResult.HasValue)
        {
            return cachedResult.Value;
        }

        bool isMember = await CheckMembershipInDatabaseAsync(context, userId, organizationId, cancellationToken);

        await TrySetCachedMembershipAsync(cacheKey, isMember, cancellationToken);

        return isMember;
    }

    private async Task<bool?> TryGetCachedMembershipAsync(string cacheKey, CancellationToken cancellationToken)
    {
        try
        {
            using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(CacheTimeoutSeconds));

            string? cachedValue = await cache.GetStringAsync(cacheKey, cts.Token);
            if (cachedValue != null && bool.TryParse(cachedValue, out bool result))
            {
                return result;
            }
        }
        catch (OperationCanceledException)
        {
            // Request or local timeout - continue without cache
        }
        catch (Exception ex)
        {
            // Redis timeout or other cache errors: fall back to database without failing the request
            if (!IsTimeoutException(ex))
            {
                LogCacheGetFailed(logger, ex);
            }
        }

        return null;
    }

    private static async Task<bool> CheckMembershipInDatabaseAsync(
        HttpContext context,
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        IMembershipRepository membershipRepository = context.RequestServices.GetRequiredService<IMembershipRepository>();
        return await membershipRepository.IsUserMemberOfOrganizationAsync(userId, organizationId, cancellationToken);
    }

    private async Task TrySetCachedMembershipAsync(string cacheKey, bool isMember, CancellationToken cancellationToken)
    {
        try
        {
            using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(CacheTimeoutSeconds));

            DistributedCacheEntryOptions cacheOptions = new()
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(MembershipCacheMinutes)
            };

            await cache.SetStringAsync(cacheKey, isMember.ToString(), cacheOptions, cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Timeout - ignore
        }
        catch (Exception ex)
        {
            if (!IsTimeoutException(ex))
            {
                LogCacheSetFailed(logger, ex);
            }
        }
    }

    private static bool IsTimeoutException(Exception ex)
    {
        return ex.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
               ex.Message.Contains("ConnectTimeout", StringComparison.OrdinalIgnoreCase);
    }

    #region LoggerMessage Definitions

    [LoggerMessage(Level = LogLevel.Warning, Message = "JWT token expired")]
    private static partial void LogTokenExpired(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "JWT token signature is invalid")]
    private static partial void LogInvalidSignature(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "JWT token validation failed")]
    private static partial void LogTokenValidationFailed(ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Error, Message = "Error validating JWT token")]
    private static partial void LogTokenValidationError(ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Missing or invalid Authorization header for path: {Path}")]
    private static partial void LogMissingAuthHeader(ILogger logger, PathString path);

    [LoggerMessage(Level = LogLevel.Error, Message = "JWT_SECRET is not configured")]
    private static partial void LogJwtSecretNotConfigured(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId} is not a member of organization {OrganizationId}")]
    private static partial void LogUserNotMember(ILogger logger, Guid userId, Guid organizationId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to track JWT token validation in Application Insights")]
    private static partial void LogTelemetryFailed(ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to get cache for membership check, falling back to database")]
    private static partial void LogCacheGetFailed(ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to set cache for membership, continuing without cache")]
    private static partial void LogCacheSetFailed(ILogger logger, Exception ex);

    #endregion LoggerMessage Definitions
}
