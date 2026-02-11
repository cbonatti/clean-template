namespace MyTemplaceX.Application.Services.Auths.Helpers;

/// <summary>
/// Builds frontend URLs for auth flows (verification, password reset, email change).
/// </summary>
public class AuthLinkBuilder
{
    private readonly AuthOptions _authOptions;

    public AuthLinkBuilder(AuthOptions authOptions)
    {
        _authOptions = authOptions ?? throw new ArgumentNullException(nameof(authOptions));
    }

    public string BuildVerificationLink(string hashedOtp)
    {
        string? baseUrl = _authOptions.FrontendUrl ?? _authOptions.NextPublicAppUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Frontend URL not configured.");
        }
        return $"{baseUrl.TrimEnd('/')}/auth/verify-email/request/{hashedOtp}";
    }

    public string BuildPasswordResetLink(Guid requestId)
    {
        string? baseUrl = _authOptions.FrontendUrl ?? _authOptions.NextPublicAppUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Frontend URL not configured.");
        }
        return $"{baseUrl.TrimEnd('/')}/auth/reset-password/request/{requestId}";
    }

    public string BuildEmailChangeLink(Guid requestId)
    {
        string? baseUrl = _authOptions.FrontendUrl ?? _authOptions.NextPublicAppUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("Frontend URL not configured.");
        }
        return $"{baseUrl.TrimEnd('/')}/auth/change-email/request/{requestId}";
    }
}
