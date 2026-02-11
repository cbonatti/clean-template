namespace MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember
{
    public sealed record MemberUser(
        Guid Id,
        string? Image,
        string Name,
        string Email,
        string Role,
        bool IsOwner,
        DateTime DateAdded,
        DateTime? LastLogin
    );
}
