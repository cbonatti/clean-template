using MyTemplaceX.Application.Abstractions.Security;

namespace MyTemplaceX.API.Helpers;

/// <summary>
/// Obtém informações do usuário atual a partir do contexto HTTP (claims/Items). Não consulta banco.
/// </summary>
public class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId => GetUserId();

    public string? UserName => GetUserName();

    public Guid? OrganizationId => GetOrganizationId();

    private Guid? GetUserId()
    {
        if (!accessor.HttpContext.Items.TryGetValue("UserId", out object? userIdObj) || userIdObj == null)
        {
            return null;
        }

        if (Guid.TryParse(userIdObj.ToString(), out Guid userId))
        {
            return userId;
        }

        return null;
    }

    private Guid? GetOrganizationId()
    {
        if (!accessor.HttpContext.Items.TryGetValue("OrganizationId", out object? orgIdObj) || orgIdObj == null)
        {
            return null;
        }

        if (Guid.TryParse(orgIdObj.ToString(), out Guid orgId))
        {
            return orgId;
        }

        return null;
    }

    private string GetUserName()
    {
        Guid? userId = GetUserId();
        if (!userId.HasValue)
        {
            return string.Empty;
        }

        string userName = string.Empty;
        if (accessor.HttpContext?.Items.TryGetValue("UserName", out object? userNameObj) == true && userNameObj != null)
        {
            userName = userNameObj?.ToString() ?? string.Empty;
        }

        return userName;
    }
}