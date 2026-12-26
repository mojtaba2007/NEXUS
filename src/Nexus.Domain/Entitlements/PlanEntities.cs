using Nexus.Domain.Shared;

namespace Nexus.Domain.Entitlements;

public sealed class Plan
{
    public Plan(Guid id, string code, string name)
    {
        Id = Ensure.NotEmpty(id);
        Code = Ensure.Text(code, 32);
        Name = Ensure.Text(name, 100);
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; }

    public string Name { get; private set; }
}

/// <summary>Immutable snapshot of a plan. Changing a plan means a new version, never an edit (SRS 4.3).</summary>
public sealed class PlanVersion
{
    public PlanVersion(Guid id, Guid planId, int versionNumber, DateTimeOffset createdAtUtc)
    {
        Id = Ensure.NotEmpty(id);
        PlanId = Ensure.NotEmpty(planId);
        VersionNumber = versionNumber > 0 ? versionNumber : throw new ArgumentOutOfRangeException(nameof(versionNumber));
        CreatedAtUtc = Ensure.Utc(createdAtUtc);
    }

    public Guid Id { get; private set; }

    public Guid PlanId { get; private set; }

    public int VersionNumber { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }
}

public sealed class PlanFeatureValue
{
    public PlanFeatureValue(Guid planVersionId, string featureKey, long value)
    {
        PlanVersionId = Ensure.NotEmpty(planVersionId);
        FeatureKey = Ensure.Text(featureKey, FeatureDefinition.KeyMaxLength);
        Value = value;
    }

    public Guid PlanVersionId { get; private set; }

    public string FeatureKey { get; private set; }

    public long Value { get; private set; }
}
