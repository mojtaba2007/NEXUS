using Nexus.Domain.Shared;

namespace Nexus.Domain.Entitlements;

public sealed class Subscription
{
    public Subscription(Guid id, Guid workspaceId, Guid planVersionId, DateTimeOffset startsAtUtc, DateTimeOffset? endsAtUtc = null)
    {
        Id = Ensure.NotEmpty(id);
        WorkspaceId = Ensure.NotEmpty(workspaceId);
        PlanVersionId = Ensure.NotEmpty(planVersionId);
        StartsAtUtc = Ensure.Utc(startsAtUtc);
        EndsAtUtc = endsAtUtc is null ? null : Ensure.Utc(endsAtUtc.Value);
        if (EndsAtUtc <= StartsAtUtc)
        {
            throw new ArgumentException("End must be after start.", nameof(endsAtUtc));
        }
    }

    public Guid Id { get; private set; }

    public Guid WorkspaceId { get; private set; }

    public Guid PlanVersionId { get; private set; }

    public DateTimeOffset StartsAtUtc { get; private set; }

    public DateTimeOffset? EndsAtUtc { get; private set; }

    public bool IsActiveAt(DateTimeOffset now) => StartsAtUtc <= now && (EndsAtUtc is null || EndsAtUtc > now);
}

/// <summary>A manual, promotional or add-on adjustment for one workspace and one feature.</summary>
public sealed class EntitlementGrant
{
    public const int NoteMaxLength = 200;

    public EntitlementGrant(
        Guid id,
        Guid workspaceId,
        string featureKey,
        long value,
        GrantSource source,
        DateTimeOffset startsAtUtc,
        DateTimeOffset? endsAtUtc = null,
        string? note = null)
    {
        Id = Ensure.NotEmpty(id);
        WorkspaceId = Ensure.NotEmpty(workspaceId);
        FeatureKey = Ensure.Text(featureKey, FeatureDefinition.KeyMaxLength);
        Value = value;
        Source = Enum.IsDefined(source) ? source : throw new ArgumentOutOfRangeException(nameof(source));
        StartsAtUtc = Ensure.Utc(startsAtUtc);
        EndsAtUtc = endsAtUtc is null ? null : Ensure.Utc(endsAtUtc.Value);
        if (EndsAtUtc <= StartsAtUtc)
        {
            throw new ArgumentException("End must be after start.", nameof(endsAtUtc));
        }

        Note = note is null ? null : Ensure.Text(note, NoteMaxLength);
    }

    public Guid Id { get; private set; }

    public Guid WorkspaceId { get; private set; }

    public string FeatureKey { get; private set; }

    public long Value { get; private set; }

    public GrantSource Source { get; private set; }

    public DateTimeOffset StartsAtUtc { get; private set; }

    public DateTimeOffset? EndsAtUtc { get; private set; }

    public string? Note { get; private set; }

    public bool IsActiveAt(DateTimeOffset now) => StartsAtUtc <= now && (EndsAtUtc is null || EndsAtUtc > now);
}

/// <summary>Consumption of a periodic quota (for example schedule.publications_per_month, period "2026-12").</summary>
public sealed class UsageCounter
{
    public const int PeriodKeyMaxLength = 16;

    public UsageCounter(Guid workspaceId, string featureKey, string periodKey, long used)
    {
        WorkspaceId = Ensure.NotEmpty(workspaceId);
        FeatureKey = Ensure.Text(featureKey, FeatureDefinition.KeyMaxLength);
        PeriodKey = Ensure.Text(periodKey, PeriodKeyMaxLength);
        Used = used >= 0 ? used : throw new ArgumentOutOfRangeException(nameof(used));
    }

    public Guid WorkspaceId { get; private set; }

    public string FeatureKey { get; private set; }

    public string PeriodKey { get; private set; }

    public long Used { get; private set; }

    public void Increase(long amount) =>
        Used = amount > 0 ? checked(Used + amount) : throw new ArgumentOutOfRangeException(nameof(amount));
}
