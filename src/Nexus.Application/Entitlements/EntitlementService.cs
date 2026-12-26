using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Nexus.Application.Abstractions;
using Nexus.Domain.Entitlements;

namespace Nexus.Application.Entitlements;

/// <summary>
/// Resolves what a workspace may do (plan + grants) and enforces flags and quotas on the server.
/// Unknown feature keys are always denied. Platform capability (platform_unsupported) joins in phase 3.
/// </summary>
public sealed class EntitlementService(IApplicationDbContext db, TimeProvider clock)
{
    public async Task<IReadOnlyList<EntitlementItem>> GetSnapshotAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        var resolved = await ResolveAllAsync(workspaceId, cancellationToken);
        return resolved.Values
            .OrderBy(entry => entry.Definition.Key, StringComparer.Ordinal)
            .Select(entry => ToItem(entry.Definition, entry.Value))
            .ToList();
    }

    /// <summary>For Flag features.</summary>
    public async Task<EntitlementDecision> RequireAsync(Guid workspaceId, string featureKey, CancellationToken cancellationToken)
    {
        var resolved = await ResolveAllAsync(workspaceId, cancellationToken);
        if (!resolved.TryGetValue(featureKey, out var entry) || entry.Definition.ValueType != FeatureValueType.Flag)
        {
            return EntitlementDecision.Deny(EntitlementReasons.UnknownFeature);
        }

        return entry.Value == 1
            ? EntitlementDecision.Allow()
            : EntitlementDecision.Deny(EntitlementReasons.UpgradeRequired);
    }

    /// <summary>For stock limits (channels, drafts, members): allowed while <paramref name="current"/> is below the limit.</summary>
    public async Task<EntitlementDecision> CheckLimitAsync(
        Guid workspaceId, string featureKey, long current, CancellationToken cancellationToken)
    {
        var resolved = await ResolveAllAsync(workspaceId, cancellationToken);
        if (!resolved.TryGetValue(featureKey, out var entry) || entry.Definition.ValueType != FeatureValueType.Limit)
        {
            return EntitlementDecision.Deny(EntitlementReasons.UnknownFeature);
        }

        if (entry.Value == FeatureDefinition.Unlimited)
        {
            return EntitlementDecision.Allow();
        }

        if (entry.Value == 0)
        {
            return EntitlementDecision.Deny(EntitlementReasons.UpgradeRequired);
        }

        return current < entry.Value
            ? EntitlementDecision.Allow()
            : EntitlementDecision.Deny(EntitlementReasons.QuotaExceeded);
    }

    /// <summary>
    /// For monthly quotas (for example schedule.publications_per_month): atomically adds
    /// <paramref name="amount"/> to this month's counter unless that would pass the limit.
    /// </summary>
    public async Task<EntitlementDecision> TryConsumeAsync(
        Guid workspaceId, string featureKey, long amount, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        var resolved = await ResolveAllAsync(workspaceId, cancellationToken);
        if (!resolved.TryGetValue(featureKey, out var entry) || entry.Definition.ValueType != FeatureValueType.Limit)
        {
            return EntitlementDecision.Deny(EntitlementReasons.UnknownFeature);
        }

        if (entry.Value == 0)
        {
            return EntitlementDecision.Deny(EntitlementReasons.UpgradeRequired);
        }

        var period = clock.GetUtcNow().ToString("yyyy-MM", CultureInfo.InvariantCulture);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await WorkspaceLock.AcquireAsync(db, workspaceId, cancellationToken);

        var counter = await db.UsageCounters.FirstOrDefaultAsync(
            candidate => candidate.WorkspaceId == workspaceId && candidate.FeatureKey == featureKey && candidate.PeriodKey == period,
            cancellationToken);
        var used = counter?.Used ?? 0;

        if (entry.Value != FeatureDefinition.Unlimited && used + amount > entry.Value)
        {
            return EntitlementDecision.Deny(EntitlementReasons.QuotaExceeded);
        }

        if (counter is null)
        {
            db.UsageCounters.Add(new UsageCounter(workspaceId, featureKey, period, amount));
        }
        else
        {
            counter.Increase(amount);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return EntitlementDecision.Allow();
    }

    private async Task<Dictionary<string, (FeatureDefinition Definition, long Value)>> ResolveAllAsync(
        Guid workspaceId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var definitions = await db.FeatureDefinitions.ToListAsync(cancellationToken);

        var planVersionId = await db.Subscriptions
            .Where(subscription => subscription.WorkspaceId == workspaceId
                && subscription.StartsAtUtc <= now
                && (subscription.EndsAtUtc == null || subscription.EndsAtUtc > now))
            .OrderByDescending(subscription => subscription.StartsAtUtc)
            .Select(subscription => (Guid?)subscription.PlanVersionId)
            .FirstOrDefaultAsync(cancellationToken);

        var planValues = planVersionId is { } versionId
            ? await db.PlanFeatureValues
                .Where(value => value.PlanVersionId == versionId)
                .ToDictionaryAsync(value => value.FeatureKey, value => value.Value, cancellationToken)
            : [];

        var grants = await db.EntitlementGrants
            .Where(grant => grant.WorkspaceId == workspaceId
                && grant.StartsAtUtc <= now
                && (grant.EndsAtUtc == null || grant.EndsAtUtc > now))
            .ToListAsync(cancellationToken);

        return definitions.ToDictionary(
            definition => definition.Key,
            definition => (
                definition,
                EntitlementResolver.Resolve(
                    definition,
                    planValues.TryGetValue(definition.Key, out var planValue) ? planValue : null,
                    grants,
                    now)));
    }

    private static EntitlementItem ToItem(FeatureDefinition definition, long value)
    {
        var unlimited = definition.ValueType == FeatureValueType.Limit && value == FeatureDefinition.Unlimited;
        var enabled = unlimited || value > 0;
        return new EntitlementItem(
            definition.Key,
            value,
            enabled,
            unlimited,
            enabled ? null : EntitlementReasons.UpgradeRequired);
    }
}
