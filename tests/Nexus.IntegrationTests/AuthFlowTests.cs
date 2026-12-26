using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace Nexus.IntegrationTests;

[Collection(SharedDatabaseDefinition.Name)]
public sealed class AuthFlowTests(PostgresFixture fixture)
{
    private const string RefreshCookie = "nexus_refresh";

    private static long phoneSequence = 5_000_000;

    public sealed record TokenResponse(string AccessToken, int ExpiresInSeconds);

    public sealed record MeResponse(Guid Id, string PhoneNumber);

    private static string NewPhone() => $"+98912{Interlocked.Increment(ref phoneSequence):D7}";

    [Fact]
    public async Task Login_me_refresh_rotation_and_reuse_detection()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var client = factory.CreateStatelessClient();
        var phone = NewPhone();

        var tokens = await LoginAsync(client, factory, phone);
        Assert.NotEmpty(tokens.Body.AccessToken);

        using var me = await GetMeAsync(client, tokens.Body.AccessToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(phone, (await me.Content.ReadFromJsonAsync<MeResponse>())!.PhoneNumber);

        using var refreshed = await RefreshAsync(client, tokens.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var newRefresh = ReadRefreshToken(refreshed);
        Assert.NotEqual(tokens.RefreshToken, newRefresh);

        // Replaying the old (rotated) token is treated as theft: it fails and revokes the whole family.
        using var replay = await RefreshAsync(client, tokens.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        using var afterReplay = await RefreshAsync(client, newRefresh);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReplay.StatusCode);
    }

    [Fact]
    public async Task Persian_digits_and_local_format_are_accepted()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var client = factory.CreateStatelessClient();
        var phone = NewPhone();
        var local = "0" + phone[3..];
        var persian = string.Concat(local.Select(c => (char)('\u06F0' + (c - '0'))));

        using var request = await client.PostAsJsonAsync("/api/auth/otp/request", new { phoneNumber = persian });
        Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);

        var code = factory.OtpSender.LastCodeFor(phone);
        var persianCode = string.Concat(code.Select(c => (char)('\u06F0' + (c - '0'))));
        using var verify = await client.PostAsJsonAsync("/api/auth/otp/verify", new { phoneNumber = persian, code = persianCode });
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
    }

    [Fact]
    public async Task Code_stops_working_after_too_many_wrong_attempts()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var client = factory.CreateStatelessClient();
        var phone = NewPhone();
        using var request = await client.PostAsJsonAsync("/api/auth/otp/request", new { phoneNumber = phone });
        var code = factory.OtpSender.LastCodeFor(phone);
        var wrong = code == "111111" ? "222222" : "111111";

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var bad = await client.PostAsJsonAsync("/api/auth/otp/verify", new { phoneNumber = phone, code = wrong });
            Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
        }

        using var good = await client.PostAsJsonAsync("/api/auth/otp/verify", new { phoneNumber = phone, code });
        Assert.Equal(HttpStatusCode.Unauthorized, good.StatusCode);
    }

    [Fact]
    public async Task A_code_can_be_used_only_once()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var client = factory.CreateStatelessClient();
        var phone = NewPhone();
        _ = await LoginAsync(client, factory, phone);

        using var second = await client.PostAsJsonAsync(
            "/api/auth/otp/verify", new { phoneNumber = phone, code = factory.OtpSender.LastCodeFor(phone) });

        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
    }

    [Fact]
    public async Task Requesting_codes_too_quickly_is_rate_limited()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var client = factory.CreateStatelessClient();
        var phone = NewPhone();

        using var first = await client.PostAsJsonAsync("/api/auth/otp/request", new { phoneNumber = phone });
        using var second = await client.PostAsJsonAsync("/api/auth/otp/request", new { phoneNumber = phone });

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.True(second.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task Invalid_phone_and_missing_token_are_rejected()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var client = factory.CreateStatelessClient();

        using var invalid = await client.PostAsJsonAsync("/api/auth/otp/request", new { phoneNumber = "12345" });
        using var anonymous = await client.GetAsync(new Uri("/api/me", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private static async Task<(TokenResponse Body, string RefreshToken)> LoginAsync(
        HttpClient client, NexusApiFactory factory, string phone)
    {
        using var request = await client.PostAsJsonAsync("/api/auth/otp/request", new { phoneNumber = phone });
        Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);

        using var verify = await client.PostAsJsonAsync(
            "/api/auth/otp/verify", new { phoneNumber = phone, code = factory.OtpSender.LastCodeFor(phone) });
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        var body = await verify.Content.ReadFromJsonAsync<TokenResponse>();
        return (body!, ReadRefreshToken(verify));
    }

    private static string ReadRefreshToken(HttpResponseMessage response)
    {
        var header = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith(RefreshCookie + "=", StringComparison.Ordinal));
        Assert.Contains("httponly", header, StringComparison.OrdinalIgnoreCase);
        return header[(RefreshCookie.Length + 1)..header.IndexOf(';', StringComparison.Ordinal)];
    }

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", $"{RefreshCookie}={refreshToken}");
        return client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> GetMeAsync(HttpClient client, string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client.SendAsync(request);
    }
}
