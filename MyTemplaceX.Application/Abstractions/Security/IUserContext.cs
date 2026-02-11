namespace MyTemplaceX.Application.Abstractions.Security;

/// <summary>
/// Interface para acesso ao contexto do usuário autenticado.
/// Os valores são extraídos do JWT token pelo JwtValidationMiddleware.
/// </summary>
public interface IUserContext
{
    /// <summary>
    /// ID do usuário autenticado
    /// </summary>
    Guid UserId { get; }

    /// <summary>
    /// ID da organização do usuário
    /// </summary>
    Guid OrganizationId { get; }

    /// <summary>
    /// Nome do usuário (pode ser nulo se não estiver disponível no token)
    /// </summary>
    string? UserName { get; }

    /// <summary>
    /// Role do usuário na organização (member, admin, superAdmin)
    /// </summary>
    string? Role { get; }

    /// <summary>
    /// Indica se o usuário é super admin
    /// </summary>
    bool IsSuperAdmin { get; }

    /// <summary>
    /// Indica se o usuário é admin (role == "admin") ou super admin
    /// </summary>
    bool IsAdmin { get; }
}
