namespace Nexus.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>
    /// PostgreSQL connection string. Never commit a real value: use user-secrets or environment variables
    /// (Database__ConnectionString).
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;
}
