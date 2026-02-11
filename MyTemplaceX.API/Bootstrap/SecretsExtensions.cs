using Azure.Identity;

namespace MyTemplaceX.API.Bootstrap
{
    public static class SecretsExtensions
    {
        public static WebApplicationBuilder UseSecrets(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            if (builder.Environment.IsProduction())
            {
                string? keyVaultUrl = builder.Configuration["KeyVault:VaultUrl"];
                if (!string.IsNullOrEmpty(keyVaultUrl))
                {
                    DefaultAzureCredential credential = new();
                    builder.Configuration.AddAzureKeyVault(
                        new Uri(keyVaultUrl),
                        credential);
                }
            }

            return builder;
        }
    }
}
