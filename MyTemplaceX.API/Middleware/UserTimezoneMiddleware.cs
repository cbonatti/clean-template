namespace MyTemplaceX.API.Middleware;

/// <summary>
/// Middleware to capture user timezone from X-User-TimeZone header
/// Stores it in HttpContext.Items for use in logging/telemetry
/// </summary>
/// <param name="next">The next</param>
/// <param name="logger">The logger</param>
public class UserTimezoneMiddleware(
    RequestDelegate next,
    ILogger<UserTimezoneMiddleware> logger)
{
    public const string TimezoneContextKey = "UserTimezone";

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        // Extract timezone from header
        string? timezoneHeader = context.Request.Headers["X-User-TimeZone"].FirstOrDefault();

        if (!string.IsNullOrEmpty(timezoneHeader))
        {
            // Store in HttpContext.Items for use in controllers/services
            context.Items[TimezoneContextKey] = timezoneHeader;

            // Log for debugging (only in development)
            if (context.RequestServices.GetRequiredService<IConfiguration>()
                .GetValue<string>("ASPNETCORE_ENVIRONMENT") == "Development")
            {
                logger.LogDebug("User timezone detected: {Timezone}", timezoneHeader);
            }
        }

        await next(context);
    }
}
