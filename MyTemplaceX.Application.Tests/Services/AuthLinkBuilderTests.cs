using FluentAssertions;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Auths.Helpers;

namespace MyTemplaceX.Application.Tests.Services;

public class AuthLinkBuilderTests
{
    private readonly AuthOptions _authOptions;

    public AuthLinkBuilderTests()
    {
        _authOptions = new AuthOptions
        {
            FrontendUrl = "https://app.example.com"
        };
    }

    [Fact]
    public void BuildVerificationLink_ReturnsCorrectUrl()
    {
        // Arrange
        AuthLinkBuilder builder = new AuthLinkBuilder(_authOptions);
        string hashedOtp = "abc123def456";

        // Act
        string result = builder.BuildVerificationLink(hashedOtp);

        // Assert
        result.Should().Be("https://app.example.com/auth/verify-email/request/abc123def456");
    }

    [Fact]
    public void BuildVerificationLink_WithTrailingSlashInBaseUrl_TrimsCorrectly()
    {
        // Arrange
        AuthOptions options = new AuthOptions { FrontendUrl = "https://app.example.com/" };
        AuthLinkBuilder builder = new AuthLinkBuilder(options);
        string hashedOtp = "xyz";

        // Act
        string result = builder.BuildVerificationLink(hashedOtp);

        // Assert
        result.Should().Be("https://app.example.com/auth/verify-email/request/xyz");
    }

    [Fact]
    public void BuildPasswordResetLink_ReturnsCorrectUrl()
    {
        // Arrange
        AuthLinkBuilder builder = new AuthLinkBuilder(_authOptions);
        Guid requestId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        string result = builder.BuildPasswordResetLink(requestId);

        // Assert
        result.Should().Be("https://app.example.com/auth/reset-password/request/11111111-1111-1111-1111-111111111111");
    }

    [Fact]
    public void BuildEmailChangeLink_ReturnsCorrectUrl()
    {
        // Arrange
        AuthLinkBuilder builder = new AuthLinkBuilder(_authOptions);
        Guid requestId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // Act
        string result = builder.BuildEmailChangeLink(requestId);

        // Assert
        result.Should().Be("https://app.example.com/auth/change-email/request/22222222-2222-2222-2222-222222222222");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, "")]
    public void BuildVerificationLink_WhenBaseUrlNotConfigured_ThrowsInvalidOperationException(string? frontendUrl, string? nextPublicAppUrl)
    {
        // Arrange
        AuthOptions options = new AuthOptions
        {
            FrontendUrl = string.IsNullOrWhiteSpace(frontendUrl) ? null : frontendUrl,
            NextPublicAppUrl = string.IsNullOrWhiteSpace(nextPublicAppUrl) ? null : nextPublicAppUrl
        };
        AuthLinkBuilder builder = new AuthLinkBuilder(options);

        // Act
        Action act = () => builder.BuildVerificationLink("hash");

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Frontend URL not configured*");
    }

    [Fact]
    public void BuildVerificationLink_WhenFrontendUrlNull_UsesNextPublicAppUrl()
    {
        // Arrange
        AuthOptions options = new AuthOptions
        {
            FrontendUrl = null,
            NextPublicAppUrl = "https://next.example.com"
        };
        AuthLinkBuilder builder = new AuthLinkBuilder(options);

        // Act
        string result = builder.BuildVerificationLink("hash");

        // Assert
        result.Should().Be("https://next.example.com/auth/verify-email/request/hash");
    }

    [Fact]
    public void Constructor_WhenAuthOptionsNull_ThrowsArgumentNullException()
    {
        // Act
        Action act = () => _ = new AuthLinkBuilder(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void BuildPasswordResetLink_WhenBaseUrlNotConfigured_ThrowsInvalidOperationException()
    {
        AuthOptions options = new AuthOptions { FrontendUrl = null, NextPublicAppUrl = null };
        AuthLinkBuilder builder = new AuthLinkBuilder(options);

        Action act = () => builder.BuildPasswordResetLink(Guid.NewGuid());

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Frontend URL not configured*");
    }

    [Fact]
    public void BuildEmailChangeLink_WhenBaseUrlNotConfigured_ThrowsInvalidOperationException()
    {
        AuthOptions options = new AuthOptions { FrontendUrl = null, NextPublicAppUrl = null };
        AuthLinkBuilder builder = new AuthLinkBuilder(options);

        Action act = () => builder.BuildEmailChangeLink(Guid.NewGuid());

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Frontend URL not configured*");
    }
}
