namespace MyTemplaceX.Application.Services.Auths;

/// <summary>
/// Serviço para verificação de permissões de autorização (políticas admin/superadmin/member).
/// </summary>
public interface IAuthorizationChecker
{
    Task<bool> IsSuperAdminAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsAdminOrSuperAdminAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> IsMemberOrSuperAdminAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
}
