using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace Nexus.IntegrationTests;

/// <summary>A signed-in test user with a ready-to-use authenticated HTTP client.</summary>
internal sealed class TestUser : IDisposable
{
    private static long sequence = 8_000_000;

    private TestUser(string phone, Guid id, HttpClient client)
    {
        Phone = phone;
        Id = id;
        Client = client;
    }

    public string Phone { get; }

    public Guid Id { get; }

    public HttpClient Client { get; }

    public static async Task<TestUser> LoginAsync(NexusApiFactory factory)
    {
        var phone = $"+98912{Interlocked.Increment(ref sequence):D7}";
        var client = factory.CreateStatelessClient();

        using var request = await client.PostAsJsonAsync("/api/auth/otp/request", new { phoneNumber = phone });
        Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);

        using var verify = await client.PostAsJsonAsync(
            "/api/auth/otp/verify", new { phoneNumber = phone, code = factory.OtpSender.LastCodeFor(phone) });
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        var token = (await verify.Content.ReadFromJsonAsync<TokenBody>())!.AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var me = (await client.GetFromJsonAsync<MeBody>(new Uri("/api/me", UriKind.Relative)))!;
        return new TestUser(phone, me.Id, client);
    }

    public void Dispose() => Client.Dispose();

    public sealed record TokenBody(string AccessToken);

    public sealed record MeBody(Guid Id);
}
