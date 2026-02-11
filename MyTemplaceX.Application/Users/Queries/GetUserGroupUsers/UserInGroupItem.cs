namespace MyTemplaceX.Application.Users.Queries.GetUserGroupUsers;

/// <summary>
/// User in group use-case result (list of users in a group or available users).
/// </summary>
public sealed record UserInGroupItem(
    Guid Id,
    string Name,
    string? ImageUrl,
    DateTime? LinkedAt
);
