namespace Nexus.Domain.Entitlements;

public enum FeatureValueType
{
    Flag = 1,
    Limit = 2,
}

/// <summary>How values from the plan and from grants combine (SRS section 5.2).</summary>
public enum MergeMode
{
    /// <summary>Highest-priority source wins: manual/promo grant, then add-on, then plan.</summary>
    Override = 1,

    /// <summary>Plan value and all active grant values are summed.</summary>
    Add = 2,

    /// <summary>Boolean: enabled when any source is enabled.</summary>
    Or = 3,
}

public enum GrantSource
{
    Manual = 1,
    Promo = 2,
    Addon = 3,
}

/// <summary>Machine-readable denial reasons returned to clients (SRS section 7).</summary>
public static class EntitlementReasons
{
    public const string UpgradeRequired = "upgrade_required";
    public const string PlatformUnsupported = "platform_unsupported";
    public const string QuotaExceeded = "quota_exceeded";
    public const string Suspended = "suspended";
    public const string UnknownFeature = "unknown_feature";
}
