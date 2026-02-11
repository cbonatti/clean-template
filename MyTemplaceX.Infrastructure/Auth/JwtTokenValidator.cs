using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MyTemplaceX.Application.Abstractions.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace MyTemplaceX.Infrastructure.Auth;

/// <summary>
/// Validates JWT bearer tokens and extracts claims using configuration (JWT_SECRET, JWT_ALLOWED_ISSUERS).
/// </summary>
public sealed partial class JwtTokenValidator : IJwtTokenValidator
{
    private const string ValidAudience = "maestroflow-api";

    private static readonly string[] DefaultIssuers = ["http://localhost:3000", "https://www.maestroflow.com.br"];

    private readonly IConfiguration _configuration;
    private readonly ILogger<JwtTokenValidator> _logger;

    public JwtTokenValidator(IConfiguration configuration, ILogger<JwtTokenValidator> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public JwtClaimsResult? ValidateAndGetClaims(string token)
    {
        string? secret = GetJwtSecret();
        if (string.IsNullOrEmpty(secret))
        {
            LogJwtSecretNotConfigured(_logger);
            throw new InvalidOperationException("JWT_SECRET is not configured.");
        }

        JwtSecurityToken jwtToken = ValidateToken(token, secret);
        return ExtractAndValidateClaims(jwtToken);
    }

    private string? GetJwtSecret()
    {
        return _configuration["JWT_SECRET"] ?? Environment.GetEnvironmentVariable("JWT_SECRET");
    }

    private JwtSecurityToken ValidateToken(string token, string secret)
    {
        byte[] key = Encoding.UTF8.GetBytes(secret);
        JwtSecurityTokenHandler tokenHandler = new();
        List<string> allowedIssuers = GetAllowedIssuers();

        TokenValidationParameters validationParameters = new()
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuers = [.. allowedIssuers],
            ValidateAudience = true,
            ValidAudience = ValidAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        tokenHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);

        if (validatedToken is not JwtSecurityToken jwtToken)
        {
            throw new SecurityTokenException("Invalid JWT token format");
        }

        return jwtToken;
    }

    private List<string> GetAllowedIssuers()
    {
        string? allowedIssuersEnv = _configuration["JWT_ALLOWED_ISSUERS"]
            ?? Environment.GetEnvironmentVariable("JWT_ALLOWED_ISSUERS");

        if (!string.IsNullOrEmpty(allowedIssuersEnv))
        {
            return allowedIssuersEnv
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct()
                .ToList();
        }

        return [.. DefaultIssuers];
    }

    private JwtClaimsResult? ExtractAndValidateClaims(JwtSecurityToken jwtToken)
    {
        Claim? userIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "userId");
        Claim? organizationIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "organizationId");

        if (userIdClaim == null || organizationIdClaim == null)
        {
            LogMissingRequiredClaims(_logger);
            return null;
        }

        if (!Guid.TryParse(userIdClaim.Value, out Guid userId) ||
            !Guid.TryParse(organizationIdClaim.Value, out Guid organizationId))
        {
            LogInvalidClaimFormat(_logger);
            return null;
        }

        return new JwtClaimsResult
        {
            UserId = userId,
            OrganizationId = organizationId,
            Role = jwtToken.Claims.FirstOrDefault(c => c.Type == "role")?.Value,
            UserName = jwtToken.Claims.FirstOrDefault(c => c.Type == "userName")?.Value,
            IsSuperAdmin = ParseIsSuperAdmin(jwtToken.Claims.FirstOrDefault(c => c.Type == "isSuperAdmin"))
        };
    }

    private static bool ParseIsSuperAdmin(Claim? claim)
    {
        if (claim == null)
        {
            return false;
        }

        return claim.Value is "True" or "true" or "1" ||
               (bool.TryParse(claim.Value, out bool parsed) && parsed);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "JWT_SECRET is not configured")]
    private static partial void LogJwtSecretNotConfigured(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Missing required claims in JWT token")]
    private static partial void LogMissingRequiredClaims(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invalid GUID format in JWT token claims")]
    private static partial void LogInvalidClaimFormat(ILogger logger);
}
