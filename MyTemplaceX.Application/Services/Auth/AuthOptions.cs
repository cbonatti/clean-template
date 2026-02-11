namespace MyTemplaceX.Application.Services.Auths;

/// <summary>
/// Configuration options for authentication (passwords, tokens, sessions, frontend URL).
/// Bound from the "Auth" configuration section.
/// </summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>Bcrypt salt length for password hashing. Default: 13.</summary>
    public int BcryptSaltLength { get; set; } = 13;

    /// <summary>Minimum password length. Default: 8.</summary>
    public int MinimumPasswordLength { get; set; } = 8;

    /// <summary>Email verification token expiry in hours. Default: 720 (30 days).</summary>
    public int EmailVerificationExpiryHours { get; set; } = 720;

    /// <summary>Email change request expiry in hours. Default: 6.</summary>
    public int EmailChangeExpiryHours { get; set; } = 6;

    /// <summary>Password reset request expiry in hours. Default: 6.</summary>
    public int PasswordResetExpiryHours { get; set; } = 6;

    /// <summary>Session max age in seconds. Default: 2592000 (30 days).</summary>
    public int SessionMaxAgeSeconds { get; set; } = 60 * 60 * 24 * 30;

    /// <summary>Frontend base URL for verification/reset/change-email links. Fallback: NextPublicAppUrl.</summary>
    public string? FrontendUrl { get; set; }

    /// <summary>Fallback frontend URL when FrontendUrl is not set (e.g. NEXT_PUBLIC_APP_URL).</summary>
    public string? NextPublicAppUrl { get; set; }

    /// <summary>Secret used for OTP hashing. Required for verification flow.</summary>
    public string? AuthSecret { get; set; }

    /// <summary>Application name used in welcome email and UI. Default: MyTemplaceX.</summary>
    public string AppName { get; set; } = "MyTemplaceX";
}
