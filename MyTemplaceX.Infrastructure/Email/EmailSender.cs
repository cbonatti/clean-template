using MyTemplaceX.Application.Abstractions.Email;
using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Resend;

namespace MyTemplaceX.Infrastructure.Email;

/// <summary>
/// Serviço genérico para envio de emails usando Resend.
/// Pode ser singleton pois não mantém estado específico por requisição.
/// Respeita o rate limit do Resend (2 requisições por segundo).
/// </summary>
public class EmailSender : IEmailSender
{
    /// <summary>Intervalo mínimo entre envios para respeitar o limite de 2 req/s do Resend.</summary>
    private static readonly TimeSpan MinIntervalBetweenSends = TimeSpan.FromMilliseconds(500);

    private static readonly SemaphoreSlim SendLock = new(1, 1);
    private static DateTime _lastSendTime = DateTime.MinValue;

    private readonly IResend _resend;
    private readonly ILogger<EmailSender> _logger;
    private readonly TelemetryClient? _telemetryClient;
    private readonly string _defaultFromEmail;
    private readonly bool _isEmailConfigured;

    public EmailSender(
        IResend resend,
        IConfiguration configuration,
        ILogger<EmailSender> logger,
        TelemetryClient? telemetryClient = null)
    {
        _resend = resend;
        _logger = logger;
        _telemetryClient = telemetryClient;
        _defaultFromEmail = EmailConfigurationHelper.GetFromEmail(configuration);
        _isEmailConfigured = EmailConfigurationHelper.IsEmailConfigured(configuration);

        EmailConfigurationHelper.LogEmailConfiguration(configuration, _logger, "EmailSender");

        if (!_isEmailConfigured)
        {
            // Track configuration missing event
            _telemetryClient?.TrackEvent("EmailConfigurationMissing", new Dictionary<string, string>
            {
                ["EmailProvider"] = "Resend",
                ["ConfigurationSource"] = "Environment"
            });
        }
    }

    public async Task<bool> SendEmailAsync(
        string to,
        string subject,
        string htmlBody,
        string? from = null,
        CancellationToken cancellationToken = default)
    {
        DateTime startTime = DateTime.UtcNow;
        string emailFrom = from ?? _defaultFromEmail;

        if (!_isEmailConfigured)
        {
            _logger.LogWarning(
                "Email não configurado (EMAIL_RESEND_API_KEY não definida). Email não enviado para {Email}",
                to);

            // Track configuration missing event
            _telemetryClient?.TrackEvent("EmailSendSkipped", new Dictionary<string, string>
            {
                ["Reason"] = "ConfigurationMissing",
                ["EmailTo"] = MaskEmail(to),
                ["EmailFrom"] = MaskEmail(emailFrom),
                ["Subject"] = subject
            });

            return false;
        }

        await SendLock.WaitAsync(cancellationToken);
        try
        {
            // Respeitar rate limit do Resend (2 requisições por segundo)
            TimeSpan elapsed = DateTime.UtcNow - _lastSendTime;
            if (elapsed < MinIntervalBetweenSends)
            {
                TimeSpan delay = MinIntervalBetweenSends - elapsed;
                await Task.Delay(delay, cancellationToken);
            }

            EmailMessage message = new()
            {
                From = emailFrom,
                To = new EmailAddressList { to },
                Subject = subject,
                HtmlBody = htmlBody
            };

            await _resend.EmailSendAsync(message, cancellationToken);
            _lastSendTime = DateTime.UtcNow;

            TimeSpan duration = DateTime.UtcNow - startTime;

            _logger.LogInformation(
                "Email enviado para {Email} com assunto: {Subject}",
                to, subject);

            // Track successful email send event
            _telemetryClient?.TrackEvent("EmailSent", new Dictionary<string, string>
            {
                ["EmailProvider"] = "Resend",
                ["EmailTo"] = MaskEmail(to),
                ["EmailFrom"] = MaskEmail(emailFrom),
                ["Subject"] = subject,
                ["Success"] = "true"
            }, new Dictionary<string, double>
            {
                ["DurationMs"] = duration.TotalMilliseconds
            });

            // Track metric for email send count
            _telemetryClient?.TrackMetric("EmailSentCount", 1, new Dictionary<string, string>
            {
                ["Provider"] = "Resend",
                ["Status"] = "Success"
            });

            return true;
        }
        catch (Exception ex)
        {
            TimeSpan duration = DateTime.UtcNow - startTime;

            _logger.LogError(ex,
                "Exceção ao enviar email para {Email} com assunto: {Subject}",
                to, subject);

            // Track exception with telemetry
            _telemetryClient?.TrackException(ex, new Dictionary<string, string>
            {
                ["EmailProvider"] = "Resend",
                ["EmailTo"] = MaskEmail(to),
                ["EmailFrom"] = MaskEmail(emailFrom),
                ["Subject"] = subject
            });

            // Track failed email send event
            _telemetryClient?.TrackEvent("EmailFailed", new Dictionary<string, string>
            {
                ["EmailProvider"] = "Resend",
                ["EmailTo"] = MaskEmail(to),
                ["EmailFrom"] = MaskEmail(emailFrom),
                ["Subject"] = subject,
                ["Success"] = "false",
                ["ExceptionType"] = ex.GetType().Name,
                ["ExceptionMessage"] = ex.Message
            }, new Dictionary<string, double>
            {
                ["DurationMs"] = duration.TotalMilliseconds
            });

            // Track metric for email failures
            _telemetryClient?.TrackMetric("EmailFailedCount", 1, new Dictionary<string, string>
            {
                ["Provider"] = "Resend",
                ["ExceptionType"] = ex.GetType().Name
            });

            // Não relançar exceção para não interromper o fluxo
            return false;
        }
        finally
        {
            SendLock.Release();
        }
    }

    /// <summary>
    /// Mascara email para privacidade (mostra apenas domínio)
    /// </summary>
    private static string MaskEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return "unknown";

        string[] parts = email.Split('@');
        if (parts.Length != 2)
            return "invalid";

        // Mostra apenas primeiro caractere + *** + domínio
        string localPart = parts[0];
        string domain = parts[1];

        if (localPart.Length <= 1)
            return $"*@{domain}";

        return $"{localPart[0]}***@{domain}";
    }
}
