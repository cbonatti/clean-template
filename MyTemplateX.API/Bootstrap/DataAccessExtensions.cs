using MyTemplateX.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MyTemplateX.API.Bootstrap
{
    public static class DataAccessExtensions
    {
        public static WebApplicationBuilder AddDataAccess(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            string? connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrEmpty(connectionString))
            {
                // Fallback to DATABASE_URL environment variable (common in cloud deployments)
                connectionString = Environment.GetEnvironmentVariable("DATABASE_URL");
            }

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseNpgsql(connectionString);
                // Suprime o warning de PendingModelChangesWarning para compatibilidade com HealthChecks UI
                options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
            });

            return builder;
        }
    }
}
