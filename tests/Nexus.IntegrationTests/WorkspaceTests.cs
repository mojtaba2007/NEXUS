using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Nexus.Domain.Entitlements;
using Xunit;

namespace Nexus.IntegrationTests;

[Collection(SharedDatabaseDefinition.Name)]
public sealed class WorkspaceTests(PostgresFixture fixture)
{
    public sealed record WorkspaceBody(Guid Id, string Name, string Role);

    public sealed record MemberBody(Guid UserId, string? PhoneNumber, string Role);

    [Fact]
    public async Task Creator_becomes_owner_sees_the_workspace_and_an_audit_entry_is_written()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var owner = await TestUser.LoginAsync(factory);

        var workspace = await CreateWorkspaceAsync(owner, "  Team A  ");

        Assert.Equal("Team A", workspace.Name);
        Assert.Equal("Owner", workspace.Role);
        var list = await owner.Client.GetFromJsonAsync<List<WorkspaceBody>>(new Uri("/api/workspaces", UriKind.Relative));
        Assert.Contains(list!, item => item.Id == workspace.Id);

        await using var context = fixture.CreateContext();
        Assert.True(await context.AuditLogs.AnyAsync(log => log.WorkspaceId == workspace.Id && log.Action == "workspace.created"));
    }

    [Fact]
    public async Task Non_members_cannot_see_or_change_another_workspace()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var owner = await TestUser.LoginAsync(factory);
        using var outsider = await TestUser.LoginAsync(factory);
        var workspace = await CreateWorkspaceAsync(owner, "Private");
        var baseUrl = $"/api/workspaces/{workspace.Id}";

        using var get = await outsider.Client.GetAsync(new Uri(baseUrl, UriKind.Relative));
        using var members = await outsider.Client.GetAsync(new Uri(baseUrl + "/members", UriKind.Relative));
        using var add = await outsider.Client.PostAsJsonAsync(baseUrl + "/members", new { phoneNumber = outsider.Phone, role = "Editor" });
        using var remove = await outsider.Client.DeleteAsync(new Uri($"{baseUrl}/members/{owner.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, members.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, remove.StatusCode);

        var outsiderList = await outsider.Client.GetFromJsonAsync<List<WorkspaceBody>>(new Uri("/api/workspaces", UriKind.Relative));
        Assert.DoesNotContain(outsiderList!, item => item.Id == workspace.Id);

        // The owner's data is untouched.
        var ownerMembers = await owner.Client.GetFromJsonAsync<List<MemberBody>>(new Uri(baseUrl + "/members", UriKind.Relative));
        Assert.Single(ownerMembers!);
    }

    [Fact]
    public async Task Role_rules_are_enforced_on_the_server()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var owner = await TestUser.LoginAsync(factory);
        using var admin = await TestUser.LoginAsync(factory);
        using var editor = await TestUser.LoginAsync(factory);
        using var viewer = await TestUser.LoginAsync(factory);
        using var extra = await TestUser.LoginAsync(factory);
        var workspace = await CreateWorkspaceAsync(owner, "Roles");
        await GrantAsync(workspace.Id, FeatureKeys.TeamMembersMax, 10);
        var members = $"/api/workspaces/{workspace.Id}/members";

        await AddAsync(owner, members, admin.Phone, "Admin", HttpStatusCode.OK);
        await AddAsync(admin, members, editor.Phone, "Editor", HttpStatusCode.OK);
        await AddAsync(admin, members, viewer.Phone, "Viewer", HttpStatusCode.OK);

        // Editors and viewers cannot manage members; owner cannot be assigned; admins cannot create admins.
        await AddAsync(editor, members, extra.Phone, "Viewer", HttpStatusCode.Forbidden);
        await AddAsync(viewer, members, extra.Phone, "Viewer", HttpStatusCode.Forbidden);
        await AddAsync(owner, members, extra.Phone, "Owner", HttpStatusCode.BadRequest);
        await AddAsync(admin, members, extra.Phone, "Admin", HttpStatusCode.Forbidden);
        await AddAsync(owner, members, viewer.Phone, "Viewer", HttpStatusCode.Conflict);

        // The owner is protected; admins cannot remove admins.
        using var removeOwner = await admin.Client.DeleteAsync(new Uri($"{members}/{owner.Id}", UriKind.Relative));
        using var removeAdminByEditor = await editor.Client.DeleteAsync(new Uri($"{members}/{admin.Id}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.Conflict, removeOwner.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, removeAdminByEditor.StatusCode);

        // Phone numbers are visible only to member managers.
        var asEditor = await editor.Client.GetFromJsonAsync<List<MemberBody>>(new Uri(members, UriKind.Relative));
        var asAdmin = await admin.Client.GetFromJsonAsync<List<MemberBody>>(new Uri(members, UriKind.Relative));
        Assert.All(asEditor!, member => Assert.Null(member.PhoneNumber));
        Assert.All(asAdmin!, member => Assert.NotNull(member.PhoneNumber));
    }

    [Fact]
    public async Task Removed_members_lose_access_and_unknown_phones_are_rejected()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var owner = await TestUser.LoginAsync(factory);
        using var member = await TestUser.LoginAsync(factory);
        var workspace = await CreateWorkspaceAsync(owner, "Access");
        await GrantAsync(workspace.Id, FeatureKeys.TeamMembersMax, 10);
        var baseUrl = $"/api/workspaces/{workspace.Id}";

        await AddAsync(owner, baseUrl + "/members", "+989129999999", "Viewer", HttpStatusCode.NotFound);
        await AddAsync(owner, baseUrl + "/members", member.Phone, "Editor", HttpStatusCode.OK);
        using var before = await member.Client.GetAsync(new Uri(baseUrl, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        using var change = await owner.Client.PutAsJsonAsync($"{baseUrl}/members/{member.Id}", new { role = "Viewer" });
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);

        using var remove = await owner.Client.DeleteAsync(new Uri($"{baseUrl}/members/{member.Id}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        using var after = await member.Client.GetAsync(new Uri(baseUrl, UriKind.Relative));
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }

    [Fact]
    public async Task Workspace_endpoints_require_authentication_and_a_valid_name()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var anonymous = factory.CreateStatelessClient();
        using var owner = await TestUser.LoginAsync(factory);

        using var unauthorized = await anonymous.GetAsync(new Uri("/api/workspaces", UriKind.Relative));
        using var blank = await owner.Client.PostAsJsonAsync("/api/workspaces", new { name = "   " });

        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
    }

    private async Task GrantAsync(Guid workspaceId, string featureKey, long value)
    {
        await using var context = fixture.CreateContext();
        context.EntitlementGrants.Add(new EntitlementGrant(
            Guid.CreateVersion7(), workspaceId, featureKey, value, GrantSource.Manual, DateTimeOffset.UtcNow.AddMinutes(-1)));
        await context.SaveChangesAsync();
    }

    private static async Task<WorkspaceBody> CreateWorkspaceAsync(TestUser user, string name)
    {
        using var response = await user.Client.PostAsJsonAsync("/api/workspaces", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<WorkspaceBody>())!;
    }

    private static async Task AddAsync(TestUser actor, string url, string phone, string role, HttpStatusCode expected)
    {
        using var response = await actor.Client.PostAsJsonAsync(url, new { phoneNumber = phone, role });
        Assert.Equal(expected, response.StatusCode);
    }
}
