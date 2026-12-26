using Nexus.Domain.Workspaces;
using Xunit;

namespace Nexus.UnitTests;

public sealed class WorkspacePermissionsTests
{
    [Theory]
    [InlineData(WorkspaceRole.Owner, true)]
    [InlineData(WorkspaceRole.Admin, true)]
    [InlineData(WorkspaceRole.Editor, false)]
    [InlineData(WorkspaceRole.Viewer, false)]
    public void Only_owner_and_admin_manage_members(WorkspaceRole role, bool expected)
    {
        Assert.Equal(expected, WorkspacePermissions.Has(role, WorkspaceAccess.ManageMembers));
    }

    [Theory]
    [InlineData(WorkspaceRole.Owner, WorkspaceRole.Admin, true)]
    [InlineData(WorkspaceRole.Owner, WorkspaceRole.Editor, true)]
    [InlineData(WorkspaceRole.Owner, WorkspaceRole.Owner, false)]
    [InlineData(WorkspaceRole.Admin, WorkspaceRole.Editor, true)]
    [InlineData(WorkspaceRole.Admin, WorkspaceRole.Viewer, true)]
    [InlineData(WorkspaceRole.Admin, WorkspaceRole.Admin, false)]
    [InlineData(WorkspaceRole.Admin, WorkspaceRole.Owner, false)]
    [InlineData(WorkspaceRole.Editor, WorkspaceRole.Viewer, false)]
    [InlineData(WorkspaceRole.Viewer, WorkspaceRole.Viewer, false)]
    public void Management_hierarchy_is_enforced(WorkspaceRole actor, WorkspaceRole target, bool expected)
    {
        Assert.Equal(expected, WorkspacePermissions.CanManage(actor, target));
    }

    [Fact]
    public void Every_defined_role_can_view_and_unknown_role_cannot()
    {
        foreach (var role in Enum.GetValues<WorkspaceRole>())
        {
            Assert.True(WorkspacePermissions.Has(role, WorkspaceAccess.ViewWorkspace));
        }

        Assert.False(WorkspacePermissions.Has((WorkspaceRole)99, WorkspaceAccess.ViewWorkspace));
    }

    [Fact]
    public void ChangeRole_rejects_unknown_role()
    {
        var member = new WorkspaceMember(Guid.CreateVersion7(), Guid.CreateVersion7(), WorkspaceRole.Viewer, DomainTestData.Now);

        member.ChangeRole(WorkspaceRole.Editor);
        Assert.Equal(WorkspaceRole.Editor, member.Role);
        Assert.Throws<ArgumentOutOfRangeException>(() => member.ChangeRole((WorkspaceRole)99));
    }
}
