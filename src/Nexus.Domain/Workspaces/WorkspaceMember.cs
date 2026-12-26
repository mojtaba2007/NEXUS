using Nexus.Domain.Shared;

namespace Nexus.Domain.Workspaces;

public sealed class WorkspaceMember
{
    public WorkspaceMember(Guid workspaceId, Guid userId, WorkspaceRole role, DateTimeOffset joinedAtUtc)
    {
        WorkspaceId = Ensure.NotEmpty(workspaceId);
        UserId = Ensure.NotEmpty(userId);
        Role = Enum.IsDefined(role)
            ? role
            : throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown workspace role.");
        JoinedAtUtc = Ensure.Utc(joinedAtUtc);
    }

    public Guid WorkspaceId { get; private set; }

    public Guid UserId { get; private set; }

    public WorkspaceRole Role { get; private set; }

    public DateTimeOffset JoinedAtUtc { get; private set; }

    public void ChangeRole(WorkspaceRole role) =>
        Role = Enum.IsDefined(role)
            ? role
            : throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown workspace role.");
}
