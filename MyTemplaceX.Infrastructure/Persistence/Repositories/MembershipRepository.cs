using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember;
using MyTemplaceX.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Infrastructure.Persistence.Repositories;

[ExcludeFromCodeCoverage]
public class MembershipRepository(ApplicationDbContext context) : IMembershipRepository
{
    public async Task<bool> IsUserMemberOfOrganizationAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        List<Guid> orgIds = await GetUserMembershipOrganizationIdsAsync(userId, cancellationToken);
        return orgIds.Contains(organizationId);
    }

    public async Task<List<Guid>> AreUsersMembersOfOrganizationAsync(List<Guid> userIds, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await context.Memberships
            .Where(m => userIds.Contains(m.UserId) && m.OrganizationId == organizationId)
            .Select(m => m.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsSuperAdminAsync(Guid userId, CancellationToken ct = default)
    {
        return context.Memberships.AnyAsync(m => m.UserId == userId && m.Role == "superAdmin", ct);
    }

    public Task<bool> IsAdminAsync(Guid userId, Guid organizationId, CancellationToken ct = default)
    {
        return context.Memberships.AnyAsync(m =>
                m.UserId == userId &&
                m.OrganizationId == organizationId &&
                m.Role == "admin", ct);
    }

    public Task<List<Guid>> GetUserMembershipOrganizationIdsAsync(Guid userId, CancellationToken ct = default)
    {
        return context.Memberships
                .Where(m => m.UserId == userId)
                .Select(m => m.OrganizationId)
                .ToListAsync(ct);
    }

    public async Task<string?> GetUserRoleAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await context.Memberships
            .Where(m => m.UserId == userId && m.OrganizationId == organizationId)
            .Select(m => m.Role)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<MemberUser>> GetOrganizationMembersAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        List<MemberUser> members = await context.Memberships
            .Where(m => m.OrganizationId == organizationId)
            .Join(
                context.Users,
                membership => membership.UserId,
                user => user.Id,
                (membership, user) => new { membership, user })
            .OrderBy(x => x.user.CreatedAt)
            .Select(x => new MemberUser(
                x.user.Id,
                x.user.Image,
                x.user.Name,
                x.user.Email ?? string.Empty,
                x.membership.Role,
                x.membership.IsOwner,
                x.user.CreatedAt,
                x.user.LastLogin
            ))
            .ToListAsync(cancellationToken);

        return members;
    }

    public async Task<Membership?> GetMembershipAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await context.Memberships
            .FirstOrDefaultAsync(m => m.UserId == userId && m.OrganizationId == organizationId, cancellationToken);
    }

    public async Task<Membership> CreateMembershipAsync(Membership membership, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(membership);
        membership.CreatedAt = DateTime.UtcNow;
        context.Memberships.Add(membership);
        return membership;
    }

    public async Task UpdateMembershipRoleAsync(Guid userId, Guid organizationId, string role, CancellationToken cancellationToken = default)
    {
        Membership? membership = await context.Memberships
            .FirstOrDefaultAsync(m => m.UserId == userId && m.OrganizationId == organizationId, cancellationToken);

        if (membership != null)
        {
            membership.Role = role;
        }
    }

    public async Task DeleteMembershipAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        Membership? membership = await context.Memberships
            .FirstOrDefaultAsync(m => m.UserId == userId && m.OrganizationId == organizationId, cancellationToken);

        if (membership != null)
        {
            context.Memberships.Remove(membership);
        }
    }

    public async Task<bool> IsOwnerAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        return await context.Memberships
            .AnyAsync(m => m.UserId == userId && m.OrganizationId == organizationId && m.IsOwner, cancellationToken);
    }

    public async Task UpdateOwnershipAsync(Guid currentOwnerId, Guid newOwnerId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        List<Membership> memberships = await context.Memberships
            .Where(m => m.OrganizationId == organizationId &&
                       (m.UserId == currentOwnerId || m.UserId == newOwnerId))
            .ToListAsync(cancellationToken);

        foreach (Membership membership in memberships)
        {
            if (membership.UserId == currentOwnerId)
            {
                membership.IsOwner = false;
            }
            else if (membership.UserId == newOwnerId)
            {
                membership.IsOwner = true;
            }
        }

    }

    public async Task DeleteUserMembershipsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        List<Membership> memberships = await context.Memberships
            .Where(m => m.UserId == userId)
            .ToListAsync(cancellationToken);

        if (memberships.Count > 0)
        {
            context.Memberships.RemoveRange(memberships);
        }
    }
}