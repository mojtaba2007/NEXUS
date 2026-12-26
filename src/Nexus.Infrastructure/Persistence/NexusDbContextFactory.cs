using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Nexus.Infrastructure.Persistence;

/// <summary>
/// Used only by "dotnet ef" at design time. The connection string is a placeholder: generating
/// migrations never connects to a database, so no real credentials are needed or stored.
/// </summary>
public sealed class NexusDbContextFactory : IDesignTimeDbContextFactory<NexusDbContext>
{
    public NexusDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<NexusDbContext>()
            .UseNpgsql("Host=localhost;Database=nexus_design_time")
            .Options;

        return new NexusDbContext(options);
    }
}
