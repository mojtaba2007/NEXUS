namespace Nexus.Domain.Entitlements;

/// <summary>
/// Pure resolution of a feature value for one workspace (Architecture section 7).
/// Priority for Override: manual/promo grant, then add-on, then plan, then catalog default (0).
/// </summary>
public static class EntitlementResolver
{
    public static long Resolve(
        FeatureDefinition definition,
        long? planValue,
        IEnumerable<EntitlementGrant> grants,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(grants);

        var active = grants
            .Where(grant => grant.FeatureKey == definition.Key && grant.IsActiveAt(now))
            .ToList();

        var resolved = definition.MergeMode switch
        {
            MergeMode.Override => ResolveOverride(planValue, active),
            MergeMode.Add => ResolveAdd(planValue, active),
            MergeMode.Or => planValue == 1 || active.Any(grant => grant.Value == 1) ? 1 : 0,
            _ => 0,
        };

        return Clamp(definition, resolved);
    }

    private static long ResolveOverride(long? planValue, List<EntitlementGrant> active)
    {
        var direct = active
            .Where(grant => grant.Source is GrantSource.Manual or GrantSource.Promo)
            .OrderByDescending(grant => grant.StartsAtUtc)
            .FirstOrDefault();
        if (direct is not null)
        {
            return direct.Value;
        }

        var addon = active
            .Where(grant => grant.Source == GrantSource.Addon)
            .OrderByDescending(grant => grant.StartsAtUtc)
            .FirstOrDefault();

        return addon?.Value ?? planValue ?? 0;
    }

    private static long ResolveAdd(long? planValue, List<EntitlementGrant> active)
    {
        var values = active.Select(grant => grant.Value).Append(planValue ?? 0).ToList();
        return values.Contains(FeatureDefinition.Unlimited) ? FeatureDefinition.Unlimited : values.Sum();
    }

    private static long Clamp(FeatureDefinition definition, long value)
    {
        if (definition.MaxValue is not { } max)
        {
            return value;
        }

        return value == FeatureDefinition.Unlimited || value > max ? max : value;
    }
}
