namespace Nexus.Domain.Workspaces;

public enum WorkspaceAccess
{
    ViewWorkspace = 1,
    ManageMembers = 2,
}

/// <summary>Role-to-permission rules for the MVP. Enforced on the server for every request.</summary>
public static class WorkspacePermissions
{
    public static bool Has(WorkspaceRole role, WorkspaceAccess permission) => permission switch
    {
        WorkspaceAccess.ViewWorkspace => Enum.IsDefined(role),
        WorkspaceAccess.ManageMembers => role is WorkspaceRole.Owner or WorkspaceRole.Admin,
        _ => false,
    };

    /// <summary>
    /// Whether <paramref name="actor"/> may add, change or remove a member holding <paramref name="target"/>.
    /// The Owner is never managed here (ownership transfer is a separate, later feature).
    /// </summary>
    public static bool CanManage(WorkspaceRole actor, WorkspaceRole target) => actor switch
    {
        WorkspaceRole.Owner => target != WorkspaceRole.Owner,
        WorkspaceRole.Admin => target is WorkspaceRole.Editor or WorkspaceRole.Viewer,
        _ => false,
    };
}
