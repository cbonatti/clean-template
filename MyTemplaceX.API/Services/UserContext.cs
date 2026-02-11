using MyTemplaceX.Application.Abstractions.Security;

namespace MyTemplaceX.API.Services;

/// <summary>
/// Implementação do contexto do usuário autenticado.
/// Os valores são extraídos do HttpContext.Items, que são populados pelo JwtValidationMiddleware.
/// Em rotas públicas (ex.: login, register) o middleware não roda, então UserId/OrganizationId ficam vazios.
/// </summary>
public class UserContext : IUserContext
{
    public Guid UserId { get; }
    public Guid OrganizationId { get; }
    public string? UserName { get; }
    public string? Role { get; }
    public bool IsSuperAdmin { get; }
    public bool IsAdmin { get; }

    public UserContext(IHttpContextAccessor httpContextAccessor)
    {
        ArgumentNullException.ThrowIfNull(httpContextAccessor);
        HttpContext? context = httpContextAccessor.HttpContext;

        if (context == null)
        {
            throw new InvalidOperationException("HttpContext is not available");
        }

        // Extract UserId and OrganizationId from HttpContext.Items (set by JwtValidationMiddleware).
        UserId = context.Items["UserId"] as Guid? ?? throw new UnauthorizedAccessException();
        OrganizationId = context.Items["OrganizationId"] is Guid orgId ? orgId : Guid.Empty;

        // Extract optional values
        UserName = context.Items["UserName"]?.ToString();
        Role = context.Items["Role"]?.ToString();
        IsSuperAdmin = context.Items["IsSuperAdmin"] is bool isSuperAdmin && isSuperAdmin;

        // IsAdmin is true if role is "admin" or "superAdmin", or if IsSuperAdmin is true
        string? roleLower = Role?.ToLowerInvariant();
        IsAdmin = IsSuperAdmin || roleLower == "admin" || roleLower == "superadmin";
    }
}