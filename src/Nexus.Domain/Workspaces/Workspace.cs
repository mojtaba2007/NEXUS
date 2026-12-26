using Nexus.Domain.Shared;

namespace Nexus.Domain.Workspaces;

public sealed class Workspace
{
    public const int NameMaxLength = 100;

    public Workspace(Guid id, string name, DateTimeOffset createdAtUtc)
    {
        Id = Ensure.NotEmpty(id);
        Name = Ensure.Text(name, NameMaxLength);
        CreatedAtUtc = Ensure.Utc(createdAtUtc);
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }
}
