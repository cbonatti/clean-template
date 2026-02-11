using System.Security.Cryptography;
using System.Text;

namespace MyTemplaceX.Application.Services.Auths.Helpers;

/// <summary>
/// Helper for generating and hashing OTP codes used in email verification.
/// </summary>
public static class OtpHelper
{
    /// <summary>
    /// Generates a random hex string of the given length, suitable for OTP display.
    /// </summary>
    public static string GenerateOtp(int length)
    {
        byte[] bytes = new byte[length];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes).ToLowerInvariant().ToUpperInvariant();
    }

    /// <summary>
    /// Hashes the OTP with the auth secret using SHA256 for storage/verification.
    /// </summary>
    public static string HashOtp(string otp, string authSecret)
    {
        string input = otp.ToUpperInvariant() + authSecret;
        byte[] bytes = Encoding.UTF8.GetBytes(input);
        byte[] hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
