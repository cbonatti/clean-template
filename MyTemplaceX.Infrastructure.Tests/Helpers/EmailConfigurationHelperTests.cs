using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.Infrastructure.Tests.Helpers;

public class EmailConfigurationHelperTests
{
    #region GetFromEmail Tests

    [Fact]
    public void GetFromEmail_WhenConfigurationHasValue_ReturnsConfigValue()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:From", "custom@example.com" }
            })
            .Build();

        // Act
        string result = EmailConfigurationHelper.GetFromEmail(configuration);

        // Assert
        result.Should().Be("custom@example.com");
    }

    [Fact]
    public void GetFromEmail_WhenConfigurationIsEmpty_ReturnsDefault()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        // Clear environment variable if set
        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_FROM");
        Environment.SetEnvironmentVariable("EMAIL_FROM", null);

        try
        {
            // Act
            string result = EmailConfigurationHelper.GetFromEmail(configuration);

            // Assert
            result.Should().Be(EmailConfigurationHelper.DefaultFromEmail);
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_FROM", originalValue);
        }
    }

    [Fact]
    public void GetFromEmail_WhenEnvVarIsSet_ReturnsEnvVarValue()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_FROM");
        Environment.SetEnvironmentVariable("EMAIL_FROM", "env@example.com");

        try
        {
            // Act
            string result = EmailConfigurationHelper.GetFromEmail(configuration);

            // Assert
            result.Should().Be("env@example.com");
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_FROM", originalValue);
        }
    }

    [Fact]
    public void GetFromEmail_WhenConfigurationIsNull_ThrowsArgumentNullException()
    {
        // Act & Assert
        Func<string> act = () => EmailConfigurationHelper.GetFromEmail(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void GetFromEmail_ConfigPrecedenceOverEnvVar()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:From", "config@example.com" }
            })
            .Build();

        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_FROM");
        Environment.SetEnvironmentVariable("EMAIL_FROM", "env@example.com");

        try
        {
            // Act
            string result = EmailConfigurationHelper.GetFromEmail(configuration);

            // Assert
            result.Should().Be("config@example.com");
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_FROM", originalValue);
        }
    }

    #endregion

    #region GetResendApiKey Tests

    [Fact]
    public void GetResendApiKey_WhenConfigurationHasValue_ReturnsConfigValue()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "re_test_key_12345" }
            })
            .Build();

        // Act
        string? result = EmailConfigurationHelper.GetResendApiKey(configuration);

        // Assert
        result.Should().Be("re_test_key_12345");
    }

    [Fact]
    public void GetResendApiKey_WhenConfigurationIsEmpty_ReturnsNull()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        // Clear environment variable if set
        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);

        try
        {
            // Act
            string? result = EmailConfigurationHelper.GetResendApiKey(configuration);

            // Assert
            result.Should().BeNull();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalValue);
        }
    }

    [Fact]
    public void GetResendApiKey_WhenEnvVarIsSet_ReturnsEnvVarValue()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", "re_env_key_67890");

        try
        {
            // Act
            string? result = EmailConfigurationHelper.GetResendApiKey(configuration);

            // Assert
            result.Should().Be("re_env_key_67890");
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalValue);
        }
    }

    [Fact]
    public void GetResendApiKey_WhenConfigurationIsNull_ThrowsArgumentNullException()
    {
        // Act & Assert
        Func<string> act = () => EmailConfigurationHelper.GetResendApiKey(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void GetResendApiKey_ConfigPrecedenceOverEnvVar()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "re_config_key" }
            })
            .Build();

        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", "re_env_key");

        try
        {
            // Act
            string? result = EmailConfigurationHelper.GetResendApiKey(configuration);

            // Assert
            result.Should().Be("re_config_key");
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalValue);
        }
    }

    #endregion

    #region IsEmailConfigured Tests

    [Fact]
    public void IsEmailConfigured_WhenApiKeyIsSet_ReturnsTrue()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "re_valid_key" }
            })
            .Build();

        // Act
        bool result = EmailConfigurationHelper.IsEmailConfigured(configuration);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsEmailConfigured_WhenApiKeyIsEmpty_ReturnsFalse()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "" }
            })
            .Build();

        // Clear environment variable
        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);

        try
        {
            // Act
            bool result = EmailConfigurationHelper.IsEmailConfigured(configuration);

            // Assert
            result.Should().BeFalse();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalValue);
        }
    }

    [Fact]
    public void IsEmailConfigured_WhenApiKeyIsWhitespace_ReturnsFalse()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "   " }
            })
            .Build();

        // Clear environment variable
        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);

        try
        {
            // Act
            bool result = EmailConfigurationHelper.IsEmailConfigured(configuration);

            // Assert
            result.Should().BeFalse();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalValue);
        }
    }

    [Fact]
    public void IsEmailConfigured_WhenApiKeyIsNull_ReturnsFalse()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        // Clear environment variable
        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);

        try
        {
            // Act
            bool result = EmailConfigurationHelper.IsEmailConfigured(configuration);

            // Assert
            result.Should().BeFalse();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalValue);
        }
    }

    [Fact]
    public void IsEmailConfigured_WhenEnvVarApiKeyIsSet_ReturnsTrue()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", "re_env_key");

        try
        {
            // Act
            bool result = EmailConfigurationHelper.IsEmailConfigured(configuration);

            // Assert
            result.Should().BeTrue();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalValue);
        }
    }

    #endregion

    #region LogEmailConfiguration Tests

    [Fact]
    public void LogEmailConfiguration_WhenConfigured_DoesNotThrow()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "re_1234567890_test_key" }
            })
            .Build();

        Mock<ILogger> mockLogger = new();
        mockLogger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        // Act & Assert - Should not throw
        Action act = () => EmailConfigurationHelper.LogEmailConfiguration(configuration, mockLogger.Object, "TestService");
        act.Should().NotThrow();
    }

    [Fact]
    public void LogEmailConfiguration_WhenNotConfigured_DoesNotThrow()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        string? originalValue = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);

        Mock<ILogger> mockLogger = new();
        mockLogger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        try
        {
            // Act & Assert - Should not throw
            Action act = () => EmailConfigurationHelper.LogEmailConfiguration(configuration, mockLogger.Object, "TestService");
            act.Should().NotThrow();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalValue);
        }
    }

    [Fact]
    public void LogEmailConfiguration_WhenLoggerIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        // Act & Assert
        Action act = () => EmailConfigurationHelper.LogEmailConfiguration(configuration, null!, "TestService");

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void LogEmailConfiguration_WhenApiKeyIsShort_DoesNotThrow()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "short" } // Less than 10 characters
            })
            .Build();

        Mock<ILogger> mockLogger = new();
        mockLogger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        // Act & Assert - Should not throw even with short key
        Action act = () => EmailConfigurationHelper.LogEmailConfiguration(configuration, mockLogger.Object, "TestService");
        act.Should().NotThrow();
    }

    [Fact]
    public void LogEmailConfiguration_WhenApiKeyExactly10Chars_DoesNotThrow()
    {
        // Arrange
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "1234567890" } // Exactly 10 characters
            })
            .Build();

        Mock<ILogger> mockLogger = new();
        mockLogger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        // Act & Assert
        Action act = () => EmailConfigurationHelper.LogEmailConfiguration(configuration, mockLogger.Object, "TestService");
        act.Should().NotThrow();
    }

    #endregion

    #region DefaultFromEmail Tests

    [Fact]
    public void DefaultFromEmail_HasExpectedValue()
    {
        // Assert
        EmailConfigurationHelper.DefaultFromEmail.Should().Be("contato@maestroflow.com");
    }

    #endregion

    #region Build Email Configuration Scenarios

    [Fact]
    public void BuildEmailConfiguration_WithCompleteConfiguration_ReturnsAllValues()
    {
        // Arrange - Build complete email configuration
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:From", "sender@example.com" },
                { "Email:ResendApiKey", "re_complete_key_12345" }
            })
            .Build();

        // Act - Build email configuration
        string fromEmail = EmailConfigurationHelper.GetFromEmail(configuration);
        string? apiKey = EmailConfigurationHelper.GetResendApiKey(configuration);
        bool isConfigured = EmailConfigurationHelper.IsEmailConfigured(configuration);

        // Assert - Verify complete configuration
        fromEmail.Should().Be("sender@example.com");
        apiKey.Should().Be("re_complete_key_12345");
        isConfigured.Should().BeTrue();
    }

    [Fact]
    public void BuildEmailConfiguration_WithEnvironmentVariables_BuildsFromEnvVars()
    {
        // Arrange - Build configuration from environment variables
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        string? originalFrom = Environment.GetEnvironmentVariable("EMAIL_FROM");
        string? originalApiKey = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");

        Environment.SetEnvironmentVariable("EMAIL_FROM", "env-sender@example.com");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", "re_env_key_67890");

        try
        {
            // Act - Build email configuration from environment
            string fromEmail = EmailConfigurationHelper.GetFromEmail(configuration);
            string? apiKey = EmailConfigurationHelper.GetResendApiKey(configuration);
            bool isConfigured = EmailConfigurationHelper.IsEmailConfigured(configuration);

            // Assert - Verify configuration built from environment
            fromEmail.Should().Be("env-sender@example.com");
            apiKey.Should().Be("re_env_key_67890");
            isConfigured.Should().BeTrue();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_FROM", originalFrom);
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalApiKey);
        }
    }

    [Fact]
    public void BuildEmailConfiguration_WithPartialConfiguration_UsesDefaultsAndFallbacks()
    {
        // Arrange - Build configuration with only API key, missing From
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "re_partial_key" }
            })
            .Build();

        string? originalFrom = Environment.GetEnvironmentVariable("EMAIL_FROM");
        Environment.SetEnvironmentVariable("EMAIL_FROM", null);

        try
        {
            // Act - Build email configuration with partial data
            string fromEmail = EmailConfigurationHelper.GetFromEmail(configuration);
            string? apiKey = EmailConfigurationHelper.GetResendApiKey(configuration);
            bool isConfigured = EmailConfigurationHelper.IsEmailConfigured(configuration);

            // Assert - Verify fallback to default From email
            fromEmail.Should().Be(EmailConfigurationHelper.DefaultFromEmail);
            apiKey.Should().Be("re_partial_key");
            isConfigured.Should().BeTrue();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_FROM", originalFrom);
        }
    }

    #endregion

    #region Handle Missing Configuration Scenarios

    [Fact]
    public void HandleMissingConfiguration_WhenAllConfigurationMissing_UsesDefaults()
    {
        // Arrange - Completely missing configuration
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        string? originalFrom = Environment.GetEnvironmentVariable("EMAIL_FROM");
        string? originalApiKey = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");

        Environment.SetEnvironmentVariable("EMAIL_FROM", null);
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);

        try
        {
            // Act - Handle missing configuration
            string fromEmail = EmailConfigurationHelper.GetFromEmail(configuration);
            string? apiKey = EmailConfigurationHelper.GetResendApiKey(configuration);
            bool isConfigured = EmailConfigurationHelper.IsEmailConfigured(configuration);

            // Assert - Verify default behavior when configuration is missing
            fromEmail.Should().Be(EmailConfigurationHelper.DefaultFromEmail);
            apiKey.Should().BeNull();
            isConfigured.Should().BeFalse();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_FROM", originalFrom);
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalApiKey);
        }
    }

    [Fact]
    public void HandleMissingConfiguration_WhenApiKeyMissing_ReturnsNotConfigured()
    {
        // Arrange - Missing API key configuration
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:From", "sender@example.com" }
            })
            .Build();

        string? originalApiKey = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);

        try
        {
            // Act - Handle missing API key
            string? apiKey = EmailConfigurationHelper.GetResendApiKey(configuration);
            bool isConfigured = EmailConfigurationHelper.IsEmailConfigured(configuration);

            // Assert - Verify email is not configured without API key
            apiKey.Should().BeNull();
            isConfigured.Should().BeFalse();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalApiKey);
        }
    }

    [Fact]
    public void HandleMissingConfiguration_WhenFromEmailMissing_UsesDefault()
    {
        // Arrange - Missing From email configuration
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "re_valid_key" }
            })
            .Build();

        string? originalFrom = Environment.GetEnvironmentVariable("EMAIL_FROM");
        Environment.SetEnvironmentVariable("EMAIL_FROM", null);

        try
        {
            // Act - Handle missing From email
            string fromEmail = EmailConfigurationHelper.GetFromEmail(configuration);

            // Assert - Verify fallback to default From email
            fromEmail.Should().Be(EmailConfigurationHelper.DefaultFromEmail);
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_FROM", originalFrom);
        }
    }

    #endregion

    #region Validate Email Settings Scenarios

    [Fact]
    public void ValidateEmailSettings_WithValidSettings_ReturnsValid()
    {
        // Arrange - Valid email settings
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:From", "valid@example.com" },
                { "Email:ResendApiKey", "re_valid_api_key_12345" }
            })
            .Build();

        // Act - Validate email settings
        string fromEmail = EmailConfigurationHelper.GetFromEmail(configuration);
        string? apiKey = EmailConfigurationHelper.GetResendApiKey(configuration);
        bool isConfigured = EmailConfigurationHelper.IsEmailConfigured(configuration);

        // Assert - Verify all settings are valid
        fromEmail.Should().NotBeNullOrWhiteSpace();
        fromEmail.Should().Contain("@");
        apiKey.Should().NotBeNullOrWhiteSpace();
        isConfigured.Should().BeTrue();
    }

    [Fact]
    public void ValidateEmailSettings_WithInvalidApiKey_ReturnsNotConfigured()
    {
        // Arrange - Invalid API key (empty, whitespace, null)
        IConfigurationRoot emptyConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "" }
            })
            .Build();

        IConfigurationRoot whitespaceConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:ResendApiKey", "   " }
            })
            .Build();

        IConfigurationRoot nullConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        string? originalApiKey = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", null);

        try
        {
            // Act & Assert - Validate that invalid API keys are rejected
            EmailConfigurationHelper.IsEmailConfigured(emptyConfig).Should().BeFalse();
            EmailConfigurationHelper.IsEmailConfigured(whitespaceConfig).Should().BeFalse();
            EmailConfigurationHelper.IsEmailConfigured(nullConfig).Should().BeFalse();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalApiKey);
        }
    }

    [Fact]
    public void ValidateEmailSettings_WithValidApiKeyFromEnvVar_ReturnsConfigured()
    {
        // Arrange - Valid API key from environment variable
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        string? originalApiKey = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", "re_env_valid_key");

        try
        {
            // Act - Validate email settings from environment
            bool isConfigured = EmailConfigurationHelper.IsEmailConfigured(configuration);
            string? apiKey = EmailConfigurationHelper.GetResendApiKey(configuration);

            // Assert - Verify environment variable API key is valid
            isConfigured.Should().BeTrue();
            apiKey.Should().Be("re_env_valid_key");
            apiKey.Should().NotBeNullOrWhiteSpace();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalApiKey);
        }
    }

    [Fact]
    public void ValidateEmailSettings_ConfigurationPrecedence_ConfigOverridesEnvVar()
    {
        // Arrange - Both config and env var set
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Email:From", "config@example.com" },
                { "Email:ResendApiKey", "re_config_key" }
            })
            .Build();

        string? originalFrom = Environment.GetEnvironmentVariable("EMAIL_FROM");
        string? originalApiKey = Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");

        Environment.SetEnvironmentVariable("EMAIL_FROM", "env@example.com");
        Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", "re_env_key");

        try
        {
            // Act - Validate settings with precedence
            string fromEmail = EmailConfigurationHelper.GetFromEmail(configuration);
            string? apiKey = EmailConfigurationHelper.GetResendApiKey(configuration);
            bool isConfigured = EmailConfigurationHelper.IsEmailConfigured(configuration);

            // Assert - Verify configuration takes precedence
            fromEmail.Should().Be("config@example.com");
            apiKey.Should().Be("re_config_key");
            isConfigured.Should().BeTrue();
        }
        finally
        {
            Environment.SetEnvironmentVariable("EMAIL_FROM", originalFrom);
            Environment.SetEnvironmentVariable("EMAIL_RESEND_API_KEY", originalApiKey);
        }
    }

    #endregion
}
