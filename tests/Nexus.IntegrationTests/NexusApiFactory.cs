using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Nexus.Application.Abstractions;

namespace Nexus.IntegrationTests;

internal sealed class NexusApiFactory(string databaseConnectionString) : WebApplicationFactory<Program>
{
    public CapturingOtpSender OtpSender { get; } = new();

    /// <summary>A client that does not store cookies, so tests control the refresh cookie explicitly.</summary>
    public HttpClient CreateStatelessClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Database:ConnectionString", databaseConnectionString);
        builder.UseSetting("Auth:JwtSigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        builder.UseSetting("Auth:TokenHashKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        builder.ConfigureTestServices(services => services.AddSingleton<IOtpSender>(OtpSender));
    }
}

/// <summary>Test double: remembers the last code "sent" to each phone number.</summary>
internal sealed class CapturingOtpSender : IOtpSender
{
    private readonly ConcurrentDictionary<string, string> codes = new();

    public string LastCodeFor(string phoneNumber) => codes[phoneNumber];

    public Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken)
    {
        codes[phoneNumber] = code;
        return Task.CompletedTask;
    }
}
