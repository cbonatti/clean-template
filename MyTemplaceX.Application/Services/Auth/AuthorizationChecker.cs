using MyTemplaceX.Application.Abstractions.Persistence;

namespace MyTemplaceX.Application.Services.Auths;

/// <summary>
/// Implementação do serviço de verificação de permissões de autorização.
/// </summary>
public class AuthorizationChecker : IAuthorizationChecker
{
    private readonly IMembershipRepository _membershipRepository;

    public AuthorizationChecker(IMembershipRepository membershipRepository)
    {
        ArgumentNullException.ThrowIfNull(membershipRepository);
        _membershipRepository = membershipRepository;
    }

    public Task<bool> IsSuperAdminAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return _membershipRepository.IsSuperAdminAsync(userId, cancellationToken);
    }

    public async Task<bool> IsAdminOrSuperAdminAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        bool isSuperAdmin = await IsSuperAdminAsync(userId, cancellationToken);
        if (isSuperAdmin)
        {
            return true;
        }

        return await _membershipRepository.IsAdminAsync(userId, organizationId, cancellationToken);
    }

    public async Task<bool> IsMemberOrSuperAdminAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        bool isSuperAdmin = await IsSuperAdminAsync(userId, cancellationToken);
        if (isSuperAdmin)
        {
            return true;
        }

        return await _membershipRepository.IsUserMemberOfOrganizationAsync(userId, organizationId, cancellationToken);
    }
}
