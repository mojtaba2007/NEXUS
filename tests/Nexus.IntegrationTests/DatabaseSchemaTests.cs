using Microsoft.EntityFrameworkCore;
using Npgsql;
using Nexus.Domain.Identity;
using Nexus.Domain.Workspaces;
using Nexus.Infrastructure.Persistence;
using Xunit;

namespace Nexus.IntegrationTests;

[Collection(SharedDatabaseDefinition.Name)]
public sealed class DatabaseSchemaTests(PostgresFixture fixture)
{
    private static long phoneSequence;

    private static DateTimeOffset Now => DateTimeOffset.UtcNow;

    private static string NewPhone() => $"+98912{Interlocked.Increment(ref phoneSequence):D7}";

    [Fact]
    public void Migrations_match_the_current_model()
    {
        using var context = fixture.CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Phone_number_must_be_unique()
    {
        await using var context = fixture.CreateContext();
        var phone = NewPhone();
        context.Users.Add(new User(Guid.CreateVersion7(), phone, Now));
        context.Users.Add(new User(Guid.CreateVersion7(), phone, Now));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());

        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }

    [Fact]
    public async Task Database_rejects_phone_numbers_that_are_not_e164_even_without_the_domain_guard()
    {
        await using var context = fixture.CreateContext();
        var invalidPhone = "09121234567";

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO users (id, phone_number, created_at_utc) VALUES ({Guid.CreateVersion7()}, {invalidPhone}, {Now})"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task Workspace_can_have_only_one_owner()
    {
        await using var context = fixture.CreateContext();
        var (workspace, first, second) = await SeedWorkspaceWithTwoUsersAsync(context);
        context.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, first.Id, WorkspaceRole.Owner, Now));
        context.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, second.Id, WorkspaceRole.Owner, Now));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());

        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }

    [Fact]
    public async Task Deleting_a_workspace_removes_its_members()
    {
        await using var context = fixture.CreateContext();
        var (workspace, first, second) = await SeedWorkspaceWithTwoUsersAsync(context);
        context.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, first.Id, WorkspaceRole.Owner, Now));
        context.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, second.Id, WorkspaceRole.Editor, Now));
        await context.SaveChangesAsync();

        var workspaceId = workspace.Id;
        await context.Workspaces.Where(w => w.Id == workspaceId).ExecuteDeleteAsync();

        Assert.Equal(0, await context.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId));
    }

    [Fact]
    public async Task A_user_who_is_still_a_member_cannot_be_deleted()
    {
        await using var context = fixture.CreateContext();
        var (workspace, first, _) = await SeedWorkspaceWithTwoUsersAsync(context);
        context.WorkspaceMembers.Add(new WorkspaceMember(workspace.Id, first.Id, WorkspaceRole.Owner, Now));
        await context.SaveChangesAsync();

        var userId = first.Id;
        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            context.Users.Where(u => u.Id == userId).ExecuteDeleteAsync());

        Assert.Equal(PostgresErrorCodes.RestrictViolation, exception.SqlState);
    }

    private static async Task<(Workspace Workspace, User First, User Second)> SeedWorkspaceWithTwoUsersAsync(
        NexusDbContext context)
    {
        var first = new User(Guid.CreateVersion7(), NewPhone(), Now);
        var second = new User(Guid.CreateVersion7(), NewPhone(), Now);
        var workspace = new Workspace(Guid.CreateVersion7(), "Test workspace", Now);
        context.Users.AddRange(first, second);
        context.Workspaces.Add(workspace);
        await context.SaveChangesAsync();

        return (workspace, first, second);
    }
}
