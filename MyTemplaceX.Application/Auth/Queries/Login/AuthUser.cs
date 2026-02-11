namespace MyTemplaceX.Application.Auth.Queries.Login;

public sealed record AuthUser(Guid Id, string Email, string Name, string? Image);
