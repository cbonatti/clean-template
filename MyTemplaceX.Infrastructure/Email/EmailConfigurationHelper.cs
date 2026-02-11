using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MyTemplaceX.Infrastructure.Email;

/// <summary>
/// Helper para configuração de email centralizada.
/// Evita duplicação de lógica entre EmailService e EmailSender.
/// </summary>
public static partial class EmailConfigurationHelper
{
    public const string DefaultFromEmail = "contato@maestroflow.com";

    /// <summary>
    /// Obtém o email de origem (From) da configuração.
    /// </summary>
    /// <param name="configuration">The config</param>
    public static string GetFromEmail(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return configuration["Email:From"]
            ?? Environment.GetEnvironmentVariable("EMAIL_FROM")
            ?? DefaultFromEmail;
    }

    /// <summary>
    /// Obtém a API Key do Resend da configuração.
    /// </summary>
    /// <param name="configuration"></param>
    /// <param name="configuration">The config</param>
    public static string? GetResendApiKey(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return configuration["Email:ResendApiKey"]
            ?? Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY");
    }

    /// <summary>
    /// Verifica se o email está configurado (tem API Key válida).
    /// </summary>
    /// <param name="configuration">The config</param>
    public static bool IsEmailConfigured(IConfiguration configuration)
    {
        string? resendApiKey = GetResendApiKey(configuration);
        return !string.IsNullOrWhiteSpace(resendApiKey);
    }

    /// <summary>
    /// Loga informações de configuração de email.
    /// </summary>
    /// <param name="configuration">The config</param>
    /// <param name="logger">The logger</param>
    /// <param name="serviceName">The service name</param>
    public static void LogEmailConfiguration(
        IConfiguration configuration,
        ILogger logger,
        string serviceName)
    {
        ArgumentNullException.ThrowIfNull(logger);
        string? resendApiKey = GetResendApiKey(configuration);
        bool isConfigured = !string.IsNullOrWhiteSpace(resendApiKey);

        if (isConfigured && !string.IsNullOrEmpty(resendApiKey))
        {
            string keyPrefix = resendApiKey.Length > 10
                ? resendApiKey.Substring(0, 10)
                : resendApiKey;
            LogEmailConfigured(logger, serviceName, keyPrefix);
        }
        else
        {
            LogEmailNotConfigured(
                logger,
                serviceName,
                configuration["Email:ResendApiKey"] ?? "null",
                Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY") ?? "null");
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{ServiceName} configurado. API Key presente (primeiros caracteres: {KeyPrefix}...)")]
    private static partial void LogEmailConfigured(ILogger logger, string serviceName, string keyPrefix);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{ServiceName} não configurado. Verificando configuração: Email:ResendApiKey = '{ConfigValue}', EMAIL_RESEND_API_KEY env var = '{EnvValue}'")]
    private static partial void LogEmailNotConfigured(ILogger logger, string serviceName, string configValue, string envValue);
}
