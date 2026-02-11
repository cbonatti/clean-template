using MyTemplaceX.API.Attributes;
using MyTemplaceX.Application.Services.Auths;

namespace MyTemplaceX.API.Middleware;

/// <summary>
/// Middleware que verifica permissões de autorização baseado em políticas
/// </summary>
public partial class AuthorizationMiddleware(
    RequestDelegate next,
    ILogger<AuthorizationMiddleware> logger)
{
    public async Task InvokeAsync(
        HttpContext context,
        IAuthorizationChecker authorizationService)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (ShouldSkipAuthorization(context))
        {
            await next(context);
            return;
        }

        if (!TryGetUserContext(context, out UserContext userContext))
        {
            await next(context);
            return;
        }

        AuthorizationResult result = await CheckAuthorizationAsync(context, authorizationService, userContext);
        if (!result.isAuthorized)
        {
            await WriteForbiddenResponseAsync(context, result.message);
            return;
        }

        await next(context);
    }

    private static bool ShouldSkipAuthorization(HttpContext context)
    {
        string path = context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/health", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Rotas públicas de auth (login, register, logout, etc.) não exigem autorização
        if (path.StartsWith("/api/auth", StringComparison.OrdinalIgnoreCase))
        {
            return path.EndsWith("/login", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith("/register", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith("/logout", StringComparison.OrdinalIgnoreCase) ||
                   path.Contains("/forgot-password", StringComparison.OrdinalIgnoreCase) ||
                   path.Contains("/reset-password", StringComparison.OrdinalIgnoreCase) ||
                   path.Contains("/verify-email", StringComparison.OrdinalIgnoreCase) ||
                   path.Contains("/resend-verification", StringComparison.OrdinalIgnoreCase) ||
                   path.Contains("/change-email", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static bool TryGetUserContext(HttpContext context, out UserContext userContext)
    {
        object? userIdObj = context.Items["UserId"];
        object? organizationIdObj = context.Items["OrganizationId"];
        object? isSuperAdminObj = context.Items["IsSuperAdmin"];

        if (userIdObj == null || organizationIdObj == null)
        {
            userContext = default;
            return false;
        }

        userContext = new UserContext(
            (Guid)userIdObj,
            (Guid)organizationIdObj,
            isSuperAdminObj is bool b && b);
        return true;
    }

    private async Task<AuthorizationResult> CheckAuthorizationAsync(
        HttpContext context,
        IAuthorizationChecker authorizationService,
        UserContext userContext)
    {
        Endpoint? endpoint = context.GetEndpoint();
        if (endpoint == null)
        {
            return AuthorizationResult.Authorized();
        }

        CancellationToken cancellationToken = context.RequestAborted;
        AuthorizationRequirement requirement = GetAuthorizationRequirement(endpoint);

        return requirement switch
        {
            AuthorizationRequirement.SuperAdmin => await CheckSuperAdminAsync(authorizationService, userContext, cancellationToken),
            AuthorizationRequirement.Admin => await CheckAdminAsync(authorizationService, userContext, cancellationToken),
            AuthorizationRequirement.Member => await CheckMemberAsync(context, authorizationService, userContext, cancellationToken),
            _ => AuthorizationResult.Authorized()
        };
    }

    private static AuthorizationRequirement GetAuthorizationRequirement(Endpoint endpoint)
    {
        if (endpoint.Metadata.GetMetadata<RequireSuperAdminAttribute>() != null)
        {
            return AuthorizationRequirement.SuperAdmin;
        }

        if (endpoint.Metadata.GetMetadata<RequireAdminAttribute>() != null)
        {
            return AuthorizationRequirement.Admin;
        }

        if (endpoint.Metadata.GetMetadata<RequireMemberAttribute>() != null)
        {
            return AuthorizationRequirement.Member;
        }

        return AuthorizationRequirement.None;
    }

    private async Task<AuthorizationResult> CheckSuperAdminAsync(
        IAuthorizationChecker authorizationService,
        UserContext userContext,
        CancellationToken cancellationToken)
    {
        if (userContext.isSuperAdmin)
        {
            return AuthorizationResult.Authorized();
        }

        bool isSuper = await authorizationService.IsSuperAdminAsync(
            userContext.userId, cancellationToken);

        if (isSuper)
        {
            return AuthorizationResult.Authorized();
        }

        LogUnauthorizedSuperAdminAccess(logger, userContext.userId);
        return AuthorizationResult.Forbidden("Forbidden: Super Admin access required");
    }

    private async Task<AuthorizationResult> CheckAdminAsync(
        IAuthorizationChecker authorizationService,
        UserContext userContext,
        CancellationToken cancellationToken)
    {
        bool isAdmin = await authorizationService.IsAdminOrSuperAdminAsync(
            userContext.userId, userContext.organizationId, cancellationToken);

        if (isAdmin)
        {
            return AuthorizationResult.Authorized();
        }

        LogUnauthorizedAdminAccess(logger, userContext.userId, userContext.organizationId);
        return AuthorizationResult.Forbidden("Forbidden: Admin access required");
    }

    /// <summary>
    /// Endpoints that operate on the current user only (no org context).
    /// When JWT has OrganizationId = Empty (e.g. user just accepted invite, session not yet updated),
    /// we allow access so they can load "my organizations" and "users/me".
    /// </summary>
    private static bool IsUserOnlyEndpoint(HttpContext context)
    {
        string path = context.Request.Path.Value ?? string.Empty;
        string method = context.Request.Method ?? string.Empty;

        if (method.Equals("GET", StringComparison.OrdinalIgnoreCase) &&
            path.Equals("/api/organizations/my-organizations", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (path.StartsWith("/api/users/me", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private async Task<AuthorizationResult> CheckMemberAsync(
        HttpContext context,
        IAuthorizationChecker authorizationService,
        UserContext userContext,
        CancellationToken cancellationToken)
    {
        // User-only endpoints (my-organizations, users/me) are allowed when org is Empty
        // so users who just accepted an invite can load their org list and profile.
        if (userContext.organizationId == Guid.Empty && IsUserOnlyEndpoint(context))
        {
            return AuthorizationResult.Authorized();
        }

        bool isMember = await authorizationService.IsMemberOrSuperAdminAsync(
            userContext.userId, userContext.organizationId, cancellationToken);

        if (isMember)
        {
            return AuthorizationResult.Authorized();
        }

        LogUnauthorizedMemberAccess(logger, userContext.userId, userContext.organizationId);
        return AuthorizationResult.Forbidden("Forbidden: Member access required");
    }

    private static async Task WriteForbiddenResponseAsync(HttpContext context, string message)
    {
        context.Response.StatusCode = 403;
        await context.Response.WriteAsync(message);
    }

    private readonly record struct UserContext(Guid userId, Guid organizationId, bool isSuperAdmin);

    private readonly record struct AuthorizationResult(bool isAuthorized, string message)
    {
        public static AuthorizationResult Authorized()
        {
            return new (true, string.Empty);
        }

        public static AuthorizationResult Forbidden(string message)
        {
            return new (false, message);
        }
    }

    private enum AuthorizationRequirement
    {
        None = 0,
        SuperAdmin = 1,
        Admin = 2,
        Member = 3
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId} attempted to access super admin endpoint")]
    private static partial void LogUnauthorizedSuperAdminAccess(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId} attempted to access admin endpoint for organization {OrganizationId}")]
    private static partial void LogUnauthorizedAdminAccess(ILogger logger, Guid userId, Guid organizationId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId} attempted to access member endpoint for organization {OrganizationId}")]
    private static partial void LogUnauthorizedMemberAccess(ILogger logger, Guid userId, Guid organizationId);
}
