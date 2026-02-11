using System.Security.Claims;
using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;

namespace MyTemplaceX.API.Telemetry;

/// <summary>
/// Telemetry initializer that adds non-sensitive JWT identifiers (sub, jti) from HttpContext.User claims to Application Insights telemetry.
/// </summary>
/// <param name="httpContextAccessor">The http context</param>
public class JwtTokenTelemetryInitializer(IHttpContextAccessor httpContextAccessor) : ITelemetryInitializer
{
    private const string ClaimSub = "sub";
    private const string ClaimJti = "jti";

    public void Initialize(ITelemetry telemetry)
    {
        ArgumentNullException.ThrowIfNull(telemetry);

        HttpContext? context = httpContextAccessor.HttpContext;
        if (context?.User?.Identity?.IsAuthenticated != true)
        {
            return;
        }

        ClaimsPrincipal user = context.User;

        // Add non-sensitive identifiers from claims: sub (subject), jti (token id)
        string? sub = user.FindFirst(ClaimSub)?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(sub))
        {
            telemetry.Context.User.Id = sub;
        }

        if (telemetry is ISupportProperties supportProperties)
        {
            string? jti = user.FindFirst(ClaimJti)?.Value;
            if (!string.IsNullOrEmpty(jti))
            {
                supportProperties.Properties["JwtJti"] = jti;
            }

            // Add organization ID from context if available
            if (context.Items.TryGetValue("OrganizationId", out object? orgId) && orgId != null)
            {
                supportProperties.Properties["OrganizationId"] = orgId.ToString() ?? "unknown";
            }
        }
    }
}