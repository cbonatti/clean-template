namespace MyTemplateX.Application.Auth.Queries.GetSession;

public sealed record UserSession(string SessionToken, DateTime Expires, DateTime CreatedAt);
