namespace Nexus.Domain.Entitlements;

/// <summary>
/// Initial catalog and plan values (SRS section 5.3). This is only the migration seed:
/// at runtime the values live in the database and change through new plan versions.
/// "introducedInPhase" values are assumptions, not stated by the SRS.
/// </summary>
public static class EntitlementCatalog
{
    public const string Free = "free";
    public const string Basic = "basic";
    public const string Pro = "pro";
    public const string Full = "full";

    /// <summary>channels.system_max from the SRS.</summary>
    public const long ChannelsSystemMax = 20;

    private static readonly DateTimeOffset SeedTime = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);

    private static readonly (string Code, string Name)[] PlanDefinitions =
    [
        (Free, "رایگان"),
        (Basic, "عادی"),
        (Pro, "پرو"),
        (Full, "کامل"),
    ];

    // key, [free, basic, pro, full]; -1 means unlimited.
    private static readonly (string Key, FeatureValueType Type, MergeMode Mode, int Phase, long? Max, long[] Values)[] Rows =
    [
        (FeatureKeys.ChannelsMax, FeatureValueType.Limit, MergeMode.Add, 3, ChannelsSystemMax, [2, 2, 8, 16]),
        (FeatureKeys.PublishInstant, FeatureValueType.Flag, MergeMode.Or, 3, null, [1, 1, 1, 1]),
        (FeatureKeys.SchedulePublicationsPerMonth, FeatureValueType.Limit, MergeMode.Add, 2, null, [10, 100, 1000, -1]),
        (FeatureKeys.DraftsMax, FeatureValueType.Limit, MergeMode.Add, 2, null, [20, 100, 1000, -1]),
        (FeatureKeys.MediaStorageMb, FeatureValueType.Limit, MergeMode.Add, 2, null, [200, 2048, 10240, 51200]),
        (FeatureKeys.TeamMembersMax, FeatureValueType.Limit, MergeMode.Add, 0, null, [1, 2, 5, 20]),
        (FeatureKeys.DeleteScheduled, FeatureValueType.Flag, MergeMode.Or, 3, null, [0, 1, 1, 1]),
        (FeatureKeys.DeleteByViews, FeatureValueType.Flag, MergeMode.Or, 3, null, [0, 0, 1, 1]),
        (FeatureKeys.DeleteRules, FeatureValueType.Flag, MergeMode.Or, 3, null, [0, 0, 0, 1]),
        (FeatureKeys.BulkOperations, FeatureValueType.Flag, MergeMode.Or, 3, null, [0, 0, 1, 1]),
        (FeatureKeys.PublishPriorityQueue, FeatureValueType.Flag, MergeMode.Or, 3, null, [0, 0, 0, 1]),
    ];

    public static IReadOnlyList<FeatureDefinition> FeatureDefinitions { get; } =
        Rows.Select(row => new FeatureDefinition(row.Key, row.Type, row.Mode, row.Phase, row.Max)).ToList();

    public static IReadOnlyList<Plan> Plans { get; } =
        PlanDefinitions.Select((plan, index) => new Plan(SeedGuid(index + 1), plan.Code, plan.Name)).ToList();

    public static IReadOnlyList<PlanVersion> PlanVersions { get; } =
        Plans.Select((plan, index) => new PlanVersion(SeedGuid(101 + index), plan.Id, 1, SeedTime)).ToList();

    public static IReadOnlyList<PlanFeatureValue> PlanValues { get; } =
        PlanVersions
            .SelectMany((version, planIndex) => Rows.Select(row => new PlanFeatureValue(version.Id, row.Key, row.Values[planIndex])))
            .ToList();

    private static Guid SeedGuid(int number) => new($"018f0000-0000-7000-8000-{number:D12}");
}
