using MyTemplaceX.Application.Abstractions.Email;
using MyTemplaceX.Infrastructure.Email;
using Resend;

namespace MyTemplaceX.API.Bootstrap
{
    public static class EmailExtensions
    {
        public static WebApplicationBuilder AddEmail(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            // Configure Resend Email Service
            string resendApiKey = builder.Configuration["Email:ResendApiKey"]
                ?? Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY")
                ?? string.Empty;

            // Log para debug (sem expor a chave completa)
            ILogger startupLogger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger("Program");
            if (!string.IsNullOrWhiteSpace(resendApiKey))
            {
                string keyPrefix = resendApiKey.Length > 10
                    ? resendApiKey[..10]
                    : resendApiKey;
                startupLogger.LogInformation(
                    "Resend API Key configurada no Program.cs (primeiros caracteres: {KeyPrefix}...)",
                    keyPrefix);
            }
            else
            {
                startupLogger.LogWarning(
                    "Resend API Key não encontrada. Verificando: Email:ResendApiKey = '{ConfigValue}', EMAIL_RESEND_API_KEY env var = '{EnvValue}'",
                    builder.Configuration["Email:ResendApiKey"] ?? "null",
                    Environment.GetEnvironmentVariable("EMAIL_RESEND_API_KEY") ?? "null");
            }

            builder.Services.AddOptions();
            builder.Services.AddHttpClient<ResendClient>();
            builder.Services.Configure<ResendClientOptions>(options => options.ApiToken = resendApiKey);
            // Registrar IResend como singleton para compatibilidade com EmailSender singleton.
            // ResendClient.Create(options, http) usa a API do próprio pacote, sem depender de IOptionsSnapshot.
            builder.Services.AddSingleton(sp =>
            {
                ResendClientOptions options = new() { ApiToken = resendApiKey };
                IHttpClientFactory httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
                HttpClient httpClient = httpClientFactory.CreateClient();
                return ResendClient.Create(options, httpClient);
            });

            // Register Email Services
            // EmailSender can be singleton as it doesn't maintain request-specific state
            // It only handles the generic email sending logic, not specific email types
            builder.Services.AddSingleton<IEmailSender, EmailSender>();

            return builder;
        }
    }
}
