using MyTemplaceX.API.Telemetry;

namespace MyTemplaceX.API.Bootstrap
{
    public static class WebApplicationBuilderExtensions
    {
        public static WebApplicationBuilder AddObservability(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            string? applicationInsightsConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"]
                    ?? Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING");

            if (!string.IsNullOrEmpty(applicationInsightsConnectionString))
            {
                builder.Services.AddApplicationInsightsTelemetry(options => options.ConnectionString = applicationInsightsConnectionString);

                // Configure telemetry for better tracking
                builder.Services.ConfigureTelemetryModule<Microsoft.ApplicationInsights.Extensibility.Implementation.Tracing.DiagnosticsTelemetryModule>(
                    (_, __) => { });

                // Register JWT token telemetry initializer (requires IHttpContextAccessor from container)
                builder.Services.AddSingleton<Microsoft.ApplicationInsights.Extensibility.ITelemetryInitializer, JwtTokenTelemetryInitializer>();
            }

            if (!builder.Environment.IsDevelopment())
            {
                builder.WebHost.UseSentry(o =>
                {
                    o.MinimumBreadcrumbLevel = LogLevel.Information;
                    o.MinimumEventLevel = LogLevel.Error;
                });

                builder.Services.AddSentry();
            }

            return builder;
        }
    }
}
