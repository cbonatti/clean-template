namespace MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember
{
    public sealed record OrganizationUserListItem(
        Guid Id,
        string Name,
        Guid UserGroupId,
        string UserGroupName,
        DateTime CreatedAt,
        DateTime? UpdatedAt
    );
}