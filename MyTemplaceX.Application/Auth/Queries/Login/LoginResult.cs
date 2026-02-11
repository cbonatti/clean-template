namespace MyTemplaceX.Application.Auth.Queries.Login;

public sealed record LoginResult(
    string SessionToken,
    DateTime Expires,
    AuthUser User,
    Guid? DefaultOrganizationId,
    string? DefaultOrganizationSlug,
    string? Role,
    bool IsSuperAdmin,
    bool IsOwner);
