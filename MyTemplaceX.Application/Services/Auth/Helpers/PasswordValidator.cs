namespace MyTemplaceX.Application.Services.Auths.Helpers;

/// <summary>
/// Validates password strength. Used by AuthService (registration, reset) and UserService (change password).
/// </summary>
public static class PasswordValidator
{
    /// <summary>
    /// Validates password meets minimum requirements. Throws ArgumentException if invalid.
    /// </summary>
    /// <param name="password">The password to validate.</param>
    /// <param name="minimumLength">Minimum required length.</param>
    /// <exception cref="ArgumentException">Thrown when password does not meet requirements.</exception>
    public static void Validate(string password, int minimumLength)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < minimumLength)
        {
            throw new ArgumentException($"Password must be at least {minimumLength} characters long.");
        }

        if (password == password.ToLowerInvariant() || password == password.ToUpperInvariant())
        {
            throw new ArgumentException("Password must contain both lower and upper case characters.");
        }

        if (!password.Any(char.IsDigit))
        {
            throw new ArgumentException("Password must contain at least one number.");
        }
    }
}
