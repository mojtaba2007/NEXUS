using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexus.Application.Entitlements;
using Nexus.Domain.Entitlements;
using Xunit;

namespace Nexus.IntegrationTests;

[Collection(SharedDatabaseDefinition.Name)]
public sealed class EntitlementTests(PostgresFixture fixture)
{
    public sealed record WorkspaceBody(Guid Id);

    public sealed record EntitlementBody(string Key, long Value, bool Enabled, bool Unlimited, string? Reason);

    [Fact]
    public async Task Seed_data_contains_every_plan_value()
    {
        await using var context = fixture.CreateContext();

        Assert.Equal(4 * 11, await context.PlanFeatureValues.CountAsync());
        Assert.Equal(11, await context.FeatureDefinitions.CountAsync());
        Assert.Equal(4, await context.PlanVersions.CountAsync());
    }

    [Fact]
    public async Task New_workspace_is_on_the_free_plan_and_members_see_the_snapshot()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var owner = await TestUser.LoginAsync(factory);
        using var outsider = await TestUser.LoginAsync(factory);
        var workspaceId = await CreateWorkspaceAsync(owner);

        var snapshot = (await owner.Client.GetFromJsonAsync<List<EntitlementBody>>(
            new Uri($"/api/workspaces/{workspaceId}/entitlements", UriKind.Relative)))!;

        Assert.Equal(11, snapshot.Count);
        Assert.Equal(1, snapshot.Single(item => item.Key == FeatureKeys.TeamMembersMax).Value);
        var scheduledDelete = snapshot.Single(item => item.Key == FeatureKeys.DeleteScheduled);
        Assert.False(scheduledDelete.Enabled);
        Assert.Equal("upgrade_required", scheduledDelete.Reason);

        using var denied = await outsider.Client.GetAsync(new Uri($"/api/workspaces/{workspaceId}/entitlements", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
    }

    [Fact]
    public async Task Free_plan_blocks_a_second_member_until_a_grant_raises_the_limit()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var owner = await TestUser.LoginAsync(factory);
        using var invited = await TestUser.LoginAsync(factory);
        var workspaceId = await CreateWorkspaceAsync(owner);
        var url = $"/api/workspaces/{workspaceId}/members";

        using var blocked = await owner.Client.PostAsJsonAsync(url, new { phoneNumber = invited.Phone, role = "Editor" });
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        using var problem = JsonDocument.Parse(await blocked.Content.ReadAsStringAsync());
        Assert.Equal("quota_exceeded", problem.RootElement.GetProperty("reason").GetString());

        await using (var context = fixture.CreateContext())
        {
            context.EntitlementGrants.Add(new EntitlementGrant(
                Guid.CreateVersion7(), workspaceId, FeatureKeys.TeamMembersMax, 1, GrantSource.Addon, DateTimeOffset.UtcNow.AddMinutes(-1)));
            await context.SaveChangesAsync();
        }

        using var allowed = await owner.Client.PostAsJsonAsync(url, new { phoneNumber = invited.Phone, role = "Editor" });
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task Parallel_consumption_never_passes_the_monthly_quota()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var owner = await TestUser.LoginAsync(factory);
        var workspaceId = await CreateWorkspaceAsync(owner);

        // The free plan allows 10 scheduled publications per month.
        var attempts = Enumerable.Range(0, 20).Select(async _ =>
        {
            using var scope = factory.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<EntitlementService>();
            var decision = await service.TryConsumeAsync(workspaceId, FeatureKeys.SchedulePublicationsPerMonth, 1, CancellationToken.None);
            return decision.Allowed;
        });
        var results = await Task.WhenAll(attempts);

        Assert.Equal(10, results.Count(allowed => allowed));
        await using var context = fixture.CreateContext();
        Assert.Equal(10, await context.UsageCounters.Where(counter => counter.WorkspaceId == workspaceId).SumAsync(counter => counter.Used));
    }

    [Fact]
    public async Task Unknown_feature_keys_are_always_denied()
    {
        await using var factory = new NexusApiFactory(fixture.ConnectionString);
        using var owner = await TestUser.LoginAsync(factory);
        var workspaceId = await CreateWorkspaceAsync(owner);
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<EntitlementService>();

        var flag = await service.RequireAsync(workspaceId, "made.up_feature", CancellationToken.None);
        var limit = await service.CheckLimitAsync(workspaceId, "made.up_feature", 0, CancellationToken.None);
        var wrongKind = await service.RequireAsync(workspaceId, FeatureKeys.ChannelsMax, CancellationToken.None);

        Assert.False(flag.Allowed);
        Assert.False(limit.Allowed);
        Assert.False(wrongKind.Allowed);
        Assert.Equal("unknown_feature", flag.Reason);
    }

    private static async Task<Guid> CreateWorkspaceAsync(TestUser user)
    {
        using var response = await user.Client.PostAsJsonAsync("/api/workspaces", new { name = "Plan test" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<WorkspaceBody>())!.Id;
    }
}
