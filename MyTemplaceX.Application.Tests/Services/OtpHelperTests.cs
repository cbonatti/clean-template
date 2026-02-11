using FluentAssertions;
using MyTemplaceX.Application.Services.Auths.Helpers;

namespace MyTemplaceX.Application.Tests.Services;

public class OtpHelperTests
{
    [Fact]
    public void GenerateOtp_ReturnsCorrectLength()
    {
        // Arrange
        int length = 3;

        // Act
        string result = OtpHelper.GenerateOtp(length);

        // Assert - 3 bytes = 6 hex chars
        result.Should().HaveLength(6);
        result.Should().MatchRegex("^[A-F0-9]+$");
    }

    [Fact]
    public void GenerateOtp_ReturnsDifferentValuesEachCall()
    {
        // Act
        string result1 = OtpHelper.GenerateOtp(4);
        string result2 = OtpHelper.GenerateOtp(4);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public void HashOtp_ReturnsDeterministicHash()
    {
        // Arrange
        string otp = "ABC123";
        string authSecret = "test-secret";

        // Act
        string hash1 = OtpHelper.HashOtp(otp, authSecret);
        string hash2 = OtpHelper.HashOtp(otp, authSecret);

        // Assert
        hash1.Should().Be(hash2);
        hash1.Should().HaveLength(64); // SHA256 hex = 64 chars
        hash1.Should().MatchRegex("^[a-f0-9]+$");
    }

    [Fact]
    public void HashOtp_DifferentOtp_ProducesDifferentHash()
    {
        // Arrange
        string authSecret = "test-secret";

        // Act
        string hash1 = OtpHelper.HashOtp("ABC123", authSecret);
        string hash2 = OtpHelper.HashOtp("XYZ789", authSecret);

        // Assert
        hash1.Should().NotBe(hash2);
    }

    [Fact]
    public void HashOtp_DifferentSecret_ProducesDifferentHash()
    {
        // Arrange
        string otp = "ABC123";

        // Act
        string hash1 = OtpHelper.HashOtp(otp, "secret1");
        string hash2 = OtpHelper.HashOtp(otp, "secret2");

        // Assert
        hash1.Should().NotBe(hash2);
    }

    [Fact]
    public void HashOtp_NormalizesOtpToUpperCase()
    {
        // Arrange
        string authSecret = "test-secret";

        // Act
        string hashLower = OtpHelper.HashOtp("abc123", authSecret);
        string hashUpper = OtpHelper.HashOtp("ABC123", authSecret);

        // Assert
        hashLower.Should().Be(hashUpper);
    }

    [Fact]
    public void GenerateOtp_WhenLengthZero_ReturnsEmptyString()
    {
        string result = OtpHelper.GenerateOtp(0);

        result.Should().BeEmpty();
    }
}
