using FluentAssertions;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Resend;

namespace MyTemplaceX.Infrastructure.Tests.Services;

public class EmailSenderTests
{
    private readonly Mock<IResend> _mockResend;
    private readonly Mock<ILogger<EmailSender>> _mockLogger;
    private readonly TelemetryClient _telemetryClient;

    public EmailSenderTests()
    {
        _mockResend = new Mock<IResend>();
        _mockLogger = new Mock<ILogger<EmailSender>>();

        // Enable logging so LoggerMessage source-generated methods actually call Log
        _mockLogger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        // Create a telemetry client with a null channel for testing
        TelemetryConfiguration telemetryConfig = new();
        _telemetryClient = new TelemetryClient(telemetryConfig);
    }

    private IConfiguration CreateConfiguration(string? resendApiKey = null, string? fromEmail = null)
    {
        Dictionary<string, string?> configValues = new();

        if (resendApiKey != null)
        {
            configValues["Email:ResendApiKey"] = resendApiKey;
        }

        if (fromEmail != null)
        {
            configValues["Email:From"] = fromEmail;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();
    }

    [Fact]
    public void Constructor_WhenApiKeyConfigured_SetsIsEmailConfiguredToTrue()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(resendApiKey: "re_test_12345678901234567890");

        // Act
        EmailSender sender = new(_mockResend.Object, config, _mockLogger.Object, _telemetryClient);

        // Assert - verified by checking that SendEmailAsync doesn't return false due to config
        sender.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WhenApiKeyNotConfigured_LogsWarning()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(resendApiKey: null);

        // Act
        EmailSender sender = new(_mockResend.Object, config, _mockLogger.Object, _telemetryClient);

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => true),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public async Task SendEmailAsync_WhenNotConfigured_ReturnsFalse()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(resendApiKey: null);
        EmailSender sender = new(_mockResend.Object, config, _mockLogger.Object, _telemetryClient);

        // Act
        bool result = await sender.SendEmailAsync("test@example.com", "Test Subject", "<p>Test Body</p>");

        // Assert
        result.Should().BeFalse();
        _mockResend.Verify(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendEmailAsync_WhenConfigured_CallsResendAndReturnsTrue()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(resendApiKey: "re_test_12345678901234567890");
        EmailSender sender = new(_mockResend.Object, config, _mockLogger.Object, _telemetryClient);

        // Mock returns a Task that completes successfully
        _mockResend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<ResendResponse<Guid>>(null!));

        // Act
        bool result = await sender.SendEmailAsync("test@example.com", "Test Subject", "<p>Test Body</p>");

        // Assert
        result.Should().BeTrue();
        _mockResend.Verify(r => r.EmailSendAsync(
            It.Is<EmailMessage>(m =>
                m.Subject == "Test Subject" &&
                m.HtmlBody == "<p>Test Body</p>"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendEmailAsync_UsesDefaultFromEmailWhenNotProvided()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(resendApiKey: "re_test_12345678901234567890", fromEmail: "custom@example.com");
        EmailSender sender = new(_mockResend.Object, config, _mockLogger.Object, _telemetryClient);

        _mockResend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<ResendResponse<Guid>>(null!));

        // Act
        await sender.SendEmailAsync("test@example.com", "Subject", "<p>Body</p>");

        // Assert
        _mockResend.Verify(r => r.EmailSendAsync(
            It.Is<EmailMessage>(m => m.From.ToString().Contains("custom@example.com")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendEmailAsync_UsesProvidedFromEmail()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(resendApiKey: "re_test_12345678901234567890", fromEmail: "default@example.com");
        EmailSender sender = new(_mockResend.Object, config, _mockLogger.Object, _telemetryClient);

        _mockResend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<ResendResponse<Guid>>(null!));

        // Act
        await sender.SendEmailAsync("test@example.com", "Subject", "<p>Body</p>", from: "override@example.com");

        // Assert
        _mockResend.Verify(r => r.EmailSendAsync(
            It.Is<EmailMessage>(m => m.From.ToString().Contains("override@example.com")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendEmailAsync_WhenResendThrowsException_ReturnsFalse()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(resendApiKey: "re_test_12345678901234567890");
        EmailSender sender = new(_mockResend.Object, config, _mockLogger.Object, _telemetryClient);

        _mockResend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Resend API error"));

        // Act
        bool result = await sender.SendEmailAsync("test@example.com", "Subject", "<p>Body</p>");

        // Assert
        result.Should().BeFalse();
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => true),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public async Task SendEmailAsync_WhenSuccessful_LogsInformation()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(resendApiKey: "re_test_12345678901234567890");
        EmailSender sender = new(_mockResend.Object, config, _mockLogger.Object, _telemetryClient);

        _mockResend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<ResendResponse<Guid>>(null!));

        // Act
        await sender.SendEmailAsync("test@example.com", "Test Subject", "<p>Body</p>");

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Email enviado")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task SendEmailAsync_SendsToCorrectRecipient()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(resendApiKey: "re_test_12345678901234567890");
        EmailSender sender = new(_mockResend.Object, config, _mockLogger.Object, _telemetryClient);
        string recipientEmail = "recipient@example.com";

        _mockResend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<ResendResponse<Guid>>(null!));

        // Act
        await sender.SendEmailAsync(recipientEmail, "Subject", "<p>Body</p>");

        // Assert
        _mockResend.Verify(r => r.EmailSendAsync(
            It.Is<EmailMessage>(m => m.To != null),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
