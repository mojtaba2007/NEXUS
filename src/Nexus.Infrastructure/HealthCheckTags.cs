namespace Nexus.Infrastructure;

public static class HealthCheckTags
{
    /// <summary>Checks tagged with this value decide readiness (/health/ready).</summary>
    public const string Ready = "ready";
}
