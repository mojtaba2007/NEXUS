using Xunit;

namespace Nexus.IntegrationTests;

/// <summary>
/// All database tests share ONE postgres:18 container for the whole run and execute one class at a time.
/// This avoids connection time-outs when several containers start in parallel.
/// </summary>
[CollectionDefinition(Name)]
public sealed class SharedDatabaseDefinition : ICollectionFixture<PostgresFixture>
{
    public const string Name = "SharedDatabase";
}
