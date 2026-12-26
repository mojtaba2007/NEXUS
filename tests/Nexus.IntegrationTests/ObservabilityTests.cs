using System.Net;
using Xunit;

namespace Nexus.IntegrationTests;

/// <summary>Needs no Docker: none of these endpoints touch the database.</summary>
public sealed class ObservabilityTests
{
    private const string UnusedDatabase =
        "Host=127.0.0.1;Port=1;Database=nexus;Username=nexus;Password=unused;Timeout=1;Pooling=false";

    private const string Header = "X-Correlation-ID";

    [Fact]
    public async Task A_valid_correlation_id_is_echoed_and_a_missing_one_is_generated()
    {
        await using var factory = new NexusApiFactory(UnusedDatabase);
        using var client = factory.CreateStatelessClient();

        using var withId = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        withId.Headers.Add(Header, "order-42.abc_1");
        using var echoed = await client.SendAsync(withId);
        using var generated = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Equal("order-42.abc_1", echoed.Headers.GetValues(Header).Single());
        Assert.Equal(32, generated.Headers.GetValues(Header).Single().Length);
    }

    [Fact]
    public async Task A_malformed_correlation_id_is_replaced()
    {
        await using var factory = new NexusApiFactory(UnusedDatabase);
        using var client = factory.CreateStatelessClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.TryAddWithoutValidation(Header, "bad value with spaces");
        using var response = await client.SendAsync(request);
        using var tooLong = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        tooLong.Headers.TryAddWithoutValidation(Header, new string('a', 65));
        using var tooLongResponse = await client.SendAsync(tooLong);

        Assert.Equal(32, response.Headers.GetValues(Header).Single().Length);
        Assert.Equal(32, tooLongResponse.Headers.GetValues(Header).Single().Length);
    }

    [Fact]
    public async Task Errors_without_a_body_are_returned_as_problem_details()
    {
        await using var factory = new NexusApiFactory(UnusedDatabase);
        using var client = factory.CreateStatelessClient();

        using var response = await client.GetAsync(new Uri("/api/workspaces", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenApi_document_is_served_in_development_and_lists_the_api()
    {
        await using var factory = new NexusApiFactory(UnusedDatabase);
        using var client = factory.CreateStatelessClient();

        using var response = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        var document = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/auth/otp/request", document, StringComparison.Ordinal);
        Assert.Contains("/api/workspaces", document, StringComparison.Ordinal);
    }
}
