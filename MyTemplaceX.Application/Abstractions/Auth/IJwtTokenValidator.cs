namespace MyTemplaceX.Application.Abstractions.Auth;

/// <summary>
/// Result of successful JWT validation with extracted claims.
/// </summary>
public sealed record JwtClaimsResult
{
    public required Guid UserId { get; init; }
    public required Guid OrganizationId { get; init; }
    public string? Role { get; init; }
    public string? UserName { get; init; }
    public bool IsSuperAdmin { get; init; }
}

/// <summary>
/// Validates JWT bearer tokens and extracts claims.
/// </summary>
public interface IJwtTokenValidator
{
    /// <summary>
    /// Validates the token (signature, issuer, audience, lifetime) and extracts claims.
    /// </summary>
    /// <param name="token">Raw JWT token string.</param>
    /// <returns>Claims if token is valid and required claims are present; null if claims are missing or invalid.</returns>
    /// <exception cref="InvalidOperationException">JWT secret is not configured.</exception>
    /// <remarks>
    /// May throw implementation-specific exceptions for token validation failure (e.g. expired token, invalid signature).
    /// </remarks>
    JwtClaimsResult? ValidateAndGetClaims(string token);
}
