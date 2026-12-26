using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Nexus.Infrastructure;

namespace Nexus.Api.Endpoints;

internal static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Liveness: the process is up. No dependency checks, so a database outage never restarts the API.
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
        });

        // Readiness: dependencies tagged "ready" (currently PostgreSQL) must respond.
        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(HealthCheckTags.Ready),
        });

        return endpoints;
    }
}
