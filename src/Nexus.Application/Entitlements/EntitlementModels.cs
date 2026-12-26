namespace Nexus.Application.Entitlements;

public sealed record EntitlementItem(string Key, long Value, bool Enabled, bool Unlimited, string? Reason);

public sealed record EntitlementDecision(bool Allowed, string? Reason)
{
    public static EntitlementDecision Allow() => new(true, null);

    public static EntitlementDecision Deny(string reason) => new(false, reason);
}
