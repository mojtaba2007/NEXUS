using System.Net;
using Xunit;

namespace Nexus.IntegrationTests;

/// <summary>Needs Docker: uses the shared postgres:18 container.</summary>
[Collection(SharedDatabaseDefinition.Name)]
public sealed class PostgresReadinessTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Readiness_is_ok_when_database_is_up()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var client = factory.CreateStatelessClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
