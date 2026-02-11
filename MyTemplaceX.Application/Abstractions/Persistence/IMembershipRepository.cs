using MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember;
using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Application.Abstractions.Persistence;

public interface IMembershipRepository
{
    Task<bool> IsUserMemberOfOrganizationAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task<List<Guid>> AreUsersMembersOfOrganizationAsync(List<Guid> userIds, Guid organizationId, CancellationToken cancellationToken = default);
    Task<bool> IsSuperAdminAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsAdminAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task<List<Guid>> GetUserMembershipOrganizationIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<string?> GetUserRoleAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task<List<MemberUser>> GetOrganizationMembersAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<Membership?> GetMembershipAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task<Membership> CreateMembershipAsync(Membership membership, CancellationToken cancellationToken = default);
    Task UpdateMembershipRoleAsync(Guid userId, Guid organizationId, string role, CancellationToken cancellationToken = default);
    Task DeleteMembershipAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task DeleteUserMembershipsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsOwnerAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
    Task UpdateOwnershipAsync(Guid currentOwnerId, Guid newOwnerId, Guid organizationId, CancellationToken cancellationToken = default);
}