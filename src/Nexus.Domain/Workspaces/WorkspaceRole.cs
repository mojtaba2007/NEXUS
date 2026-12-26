namespace Nexus.Domain.Workspaces;

/// <summary>
/// Fixed roles for the MVP (SRS: "Enum ثابت"). The concrete set is an assumption to be confirmed;
/// values are persisted, so never renumber.
/// </summary>
public enum WorkspaceRole
{
    Owner = 1,
    Admin = 2,
    Editor = 3,
    Viewer = 4,
}
