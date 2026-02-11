using System.Threading.RateLimiting;

namespace MyTemplaceX.API.Bootstrap
{
    public static class RateLimitingExtensions
    {
        public static WebApplicationBuilder AddRateLimiting(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            bool enabled = builder.Configuration.GetValue("RateLimiting:Enabled", true);
            if (!enabled)
            {
                return builder;
            }

            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.HttpContext.Response.ContentType = "application/json";
                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new { error = "Too many requests. Please try again later." },
                        cancellationToken);
                };

                options
                    .AddPolicy("global", context =>
                        RateLimitPartition.GetSlidingWindowLimiter(
                            partitionKey: GetClientIpAddress(context),
                            factory: _ => new SlidingWindowRateLimiterOptions
                            {
                                PermitLimit = 100,
                                Window = TimeSpan.FromMinutes(1),
                                SegmentsPerWindow = 4
                            }))
                    .AddPolicy("auth-strict", context =>
                        RateLimitPartition.GetSlidingWindowLimiter(
                            partitionKey: GetClientIpAddress(context),
                            factory: _ => new SlidingWindowRateLimiterOptions
                            {
                                PermitLimit = 5,
                                Window = TimeSpan.FromMinutes(5),
                                SegmentsPerWindow = 5
                            }))
                    .AddPolicy("auth-normal", context =>
                        RateLimitPartition.GetSlidingWindowLimiter(
                            partitionKey: GetClientIpAddress(context),
                            factory: _ => new SlidingWindowRateLimiterOptions
                            {
                                PermitLimit = 10,
                                Window = TimeSpan.FromMinutes(1),
                                SegmentsPerWindow = 4
                            }));
            });

            return builder;
        }

        private static string GetClientIpAddress(HttpContext context)
        {
            // Check for forwarded IP (when behind a proxy/load balancer)
            string? forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                // X-Forwarded-For can contain multiple IPs, take the first one (original client)
                return forwardedFor.Split(',')[0].Trim();
            }

            return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        }
    }
}
