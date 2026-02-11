using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Application.Abstractions.Persistence;

public interface IInvitationRepository
{
    Task<Invitation?> GetInvitationByIdAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default);
    Task<Invitation?> GetInvitationByIdWithoutOrgCheckAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Invitation?> GetInvitationByTokenAsync(Guid token, CancellationToken cancellationToken = default);
    Task<List<Invitation>> GetInvitationsByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> CanInviteAsync(string email, Guid organizationId, CancellationToken cancellationToken = default);
    Task<Invitation> CreateInvitationAsync(Invitation invitation, CancellationToken cancellationToken = default);
    Task<Invitation> UpdateInvitationAsync(Invitation invitation, CancellationToken cancellationToken = default);
    Task DeleteInvitationAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default);
    Task DeleteInvitationsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<Invitation?> GetPendingInvitationByIdAndEmailAsync(Guid invitationId, string email, CancellationToken cancellationToken = default);
    Task UpdateInvitationStatusAsync(Guid invitationId, string status, CancellationToken cancellationToken = default);
}