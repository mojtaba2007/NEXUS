using Nexus.Domain.Entitlements;
using Xunit;

namespace Nexus.UnitTests;

public sealed class EntitlementTests
{
    private static readonly Guid Workspace = Guid.CreateVersion7();

    private static FeatureDefinition Definition(string key) =>
        EntitlementCatalog.FeatureDefinitions.Single(definition => definition.Key == key);

    private static long PlanValue(string planCode, string key)
    {
        var plan = EntitlementCatalog.Plans.Single(candidate => candidate.Code == planCode);
        var version = EntitlementCatalog.PlanVersions.Single(candidate => candidate.PlanId == plan.Id);
        return EntitlementCatalog.PlanValues.Single(value => value.PlanVersionId == version.Id && value.FeatureKey == key).Value;
    }

    private static EntitlementGrant Grant(string key, long value, GrantSource source, int startOffsetMinutes = -1, int? endOffsetMinutes = null) =>
        new(
            Guid.CreateVersion7(),
            Workspace,
            key,
            value,
            source,
            DomainTestData.Now.AddMinutes(startOffsetMinutes),
            endOffsetMinutes is null ? null : DomainTestData.Now.AddMinutes(endOffsetMinutes.Value));

    [Theory]
    [InlineData("channels.max", 2L, 2L, 8L, 16L)]
    [InlineData("publish.instant", 1L, 1L, 1L, 1L)]
    [InlineData("schedule.publications_per_month", 10L, 100L, 1000L, -1L)]
    [InlineData("drafts.max", 20L, 100L, 1000L, -1L)]
    [InlineData("media.storage_mb", 200L, 2048L, 10240L, 51200L)]
    [InlineData("team.members.max", 1L, 2L, 5L, 20L)]
    [InlineData("delete.scheduled", 0L, 1L, 1L, 1L)]
    [InlineData("delete.by_views", 0L, 0L, 1L, 1L)]
    [InlineData("delete.rules", 0L, 0L, 0L, 1L)]
    [InlineData("bulk.operations", 0L, 0L, 1L, 1L)]
    [InlineData("publish.priority_queue", 0L, 0L, 0L, 1L)]
    public void Resolved_values_without_grants_match_the_srs_table(string key, long free, long basic, long pro, long full)
    {
        var definition = Definition(key);
        var expected = new Dictionary<string, long>
        {
            [EntitlementCatalog.Free] = free,
            [EntitlementCatalog.Basic] = basic,
            [EntitlementCatalog.Pro] = pro,
            [EntitlementCatalog.Full] = full,
        };

        foreach (var (plan, value) in expected)
        {
            var resolved = EntitlementResolver.Resolve(definition, PlanValue(plan, key), [], DomainTestData.Now);
            Assert.Equal(value, resolved);
        }
    }

    [Fact]
    public void Seed_is_complete_and_every_value_is_valid_for_its_feature()
    {
        Assert.Equal(11, EntitlementCatalog.FeatureDefinitions.Count);
        Assert.Equal(4 * 11, EntitlementCatalog.PlanValues.Count);

        foreach (var value in EntitlementCatalog.PlanValues)
        {
            var definition = Definition(value.FeatureKey);
            Assert.True(definition.IsValidValue(value.Value));
        }
    }

    [Fact]
    public void Add_mode_sums_plan_and_all_active_grants()
    {
        var definition = Definition(FeatureKeys.TeamMembersMax);
        var grants = new[]
        {
            Grant(FeatureKeys.TeamMembersMax, 3, GrantSource.Addon),
            Grant(FeatureKeys.TeamMembersMax, 1, GrantSource.Manual),
            Grant(FeatureKeys.TeamMembersMax, 100, GrantSource.Promo, startOffsetMinutes: -60, endOffsetMinutes: -30),
            Grant(FeatureKeys.TeamMembersMax, 100, GrantSource.Promo, startOffsetMinutes: 30),
            Grant(FeatureKeys.DraftsMax, 100, GrantSource.Manual),
        };

        Assert.Equal(2 + 3 + 1, EntitlementResolver.Resolve(definition, 2, grants, DomainTestData.Now));
    }

    [Fact]
    public void Unlimited_wins_in_add_mode_and_system_ceiling_is_enforced()
    {
        var drafts = Definition(FeatureKeys.DraftsMax);
        var channels = Definition(FeatureKeys.ChannelsMax);

        Assert.Equal(-1, EntitlementResolver.Resolve(drafts, -1, [Grant(FeatureKeys.DraftsMax, 5, GrantSource.Addon)], DomainTestData.Now));
        Assert.Equal(20, EntitlementResolver.Resolve(channels, 16, [Grant(FeatureKeys.ChannelsMax, 10, GrantSource.Addon)], DomainTestData.Now));
        Assert.False(channels.IsValidValue(21));
        Assert.False(channels.IsValidValue(-1));
    }

    [Fact]
    public void Or_mode_enables_the_feature_when_any_source_enables_it()
    {
        var definition = Definition(FeatureKeys.DeleteRules);

        Assert.Equal(0, EntitlementResolver.Resolve(definition, 0, [], DomainTestData.Now));
        Assert.Equal(1, EntitlementResolver.Resolve(definition, 0, [Grant(FeatureKeys.DeleteRules, 1, GrantSource.Promo)], DomainTestData.Now));
        Assert.Equal(0, EntitlementResolver.Resolve(definition, null, [], DomainTestData.Now));
    }

    [Fact]
    public void Override_mode_prefers_manual_then_addon_then_plan()
    {
        var definition = new FeatureDefinition("test.flag_limit", FeatureValueType.Limit, MergeMode.Override, 0);
        var addon = Grant("test.flag_limit", 7, GrantSource.Addon);
        var manual = Grant("test.flag_limit", 9, GrantSource.Manual);

        Assert.Equal(4, EntitlementResolver.Resolve(definition, 4, [], DomainTestData.Now));
        Assert.Equal(7, EntitlementResolver.Resolve(definition, 4, [addon], DomainTestData.Now));
        Assert.Equal(9, EntitlementResolver.Resolve(definition, 4, [addon, manual], DomainTestData.Now));
        Assert.Equal(0, EntitlementResolver.Resolve(definition, null, [], DomainTestData.Now));
    }

    [Fact]
    public void Definitions_reject_inconsistent_configuration()
    {
        Assert.Throws<ArgumentException>(() => _ = new FeatureDefinition("a.b", FeatureValueType.Flag, MergeMode.Add, 0));
        Assert.Throws<ArgumentException>(() => _ = new FeatureDefinition("a.b", FeatureValueType.Limit, MergeMode.Or, 0));
        Assert.Throws<ArgumentException>(() => _ = new FeatureDefinition("NoDots", FeatureValueType.Limit, MergeMode.Add, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new FeatureDefinition("a.b", FeatureValueType.Flag, MergeMode.Or, 0, 5));
    }
}
