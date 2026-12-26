using Nexus.Domain.Auditing;
using Nexus.Domain.Workspaces;
using Xunit;

namespace Nexus.UnitTests;

public sealed class WorkspaceAndAuditTests
{
    [Fact]
    public void Workspace_name_is_required_and_limited()
    {
        var id = Guid.CreateVersion7();

        Assert.ThrowsAny<ArgumentException>(() => _ = new Workspace(id, "   ", DomainTestData.Now));
        Assert.Throws<ArgumentException>(() => _ = new Workspace(id, new string('a', Workspace.NameMaxLength + 1), DomainTestData.Now));

        var workspace = new Workspace(id, new string('a', Workspace.NameMaxLength), DomainTestData.Now);
        Assert.Equal(Workspace.NameMaxLength, workspace.Name.Length);
    }

    [Fact]
    public void WorkspaceMember_rejects_unknown_role()
    {
        var member = new WorkspaceMember(Guid.CreateVersion7(), Guid.CreateVersion7(), WorkspaceRole.Editor, DomainTestData.Now);
        Assert.Equal(WorkspaceRole.Editor, member.Role);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => _ = new WorkspaceMember(Guid.CreateVersion7(), Guid.CreateVersion7(), (WorkspaceRole)99, DomainTestData.Now));
    }

    [Fact]
    public void AuditLog_requires_action_and_correlation_id_within_limits()
    {
        var id = Guid.CreateVersion7();

        Assert.ThrowsAny<ArgumentException>(() => _ = new AuditLog(id, DomainTestData.Now, "", "corr-1"));
        Assert.Throws<ArgumentException>(
            () => _ = new AuditLog(id, DomainTestData.Now, new string('x', AuditLog.ActionMaxLength + 1), "corr-1"));
        Assert.ThrowsAny<ArgumentException>(() => _ = new AuditLog(id, DomainTestData.Now, "workspace.created", " "));

        var log = new AuditLog(id, DomainTestData.Now, "workspace.created", "corr-1", workspaceId: Guid.CreateVersion7());
        Assert.Null(log.EntityType);
    }
}
