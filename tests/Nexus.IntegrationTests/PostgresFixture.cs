using Microsoft.EntityFrameworkCore;
using Nexus.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace Nexus.IntegrationTests;

/// <summary>One real postgres:18 container for the whole test run, migrated once. Needs Docker.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder()
        .WithImage("postgres:18")
        .Build();

    // Generous connect timeout: Docker Desktop can be slow to accept the first connections.
    public string ConnectionString => container.GetConnectionString() + ";Timeout=60;Command Timeout=60";

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    public NexusDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<NexusDbContext>()
            .UseNpgsql(ConnectionString)
            .Options);
}
