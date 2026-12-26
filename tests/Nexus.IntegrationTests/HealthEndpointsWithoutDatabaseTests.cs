using System.Net;
using Xunit;

namespace Nexus.IntegrationTests;

/// <summary>Needs no Docker: the connection string points to a closed port.</summary>
public sealed class HealthEndpointsWithoutDatabaseTests
{
    private const string UnreachableDatabase =
        "Host=127.0.0.1;Port=1;Database=nexus;Username=nexus;Password=unused;Timeout=1;Pooling=false";

    [Fact]
    public async Task Liveness_is_ok_even_when_database_is_down()
    {
        await using var factory = new NexusApiFactory(UnreachableDatabase);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Readiness_is_unavailable_when_database_is_down()
    {
        await using var factory = new NexusApiFactory(UnreachableDatabase);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
