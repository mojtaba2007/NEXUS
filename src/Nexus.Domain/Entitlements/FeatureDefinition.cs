using System.Text.RegularExpressions;
using Nexus.Domain.Shared;

namespace Nexus.Domain.Entitlements;

public sealed partial class FeatureDefinition
{
    public const int KeyMaxLength = 100;

    /// <summary>Stored value meaning "no limit" for Integer features.</summary>
    public const long Unlimited = -1;

    public FeatureDefinition(
        string key,
        FeatureValueType valueType,
        MergeMode mergeMode,
        int introducedInPhase,
        long? maxValue = null)
    {
        Key = Ensure.Text(key, KeyMaxLength);
        if (!KeyRegex().IsMatch(Key))
        {
            throw new ArgumentException("Feature key must be lowercase words separated by '.' or '_'.", nameof(key));
        }

        var modeFits = valueType == FeatureValueType.Flag
            ? mergeMode is MergeMode.Or or MergeMode.Override
            : mergeMode is MergeMode.Add or MergeMode.Override;
        if (!Enum.IsDefined(valueType) || !modeFits)
        {
            throw new ArgumentException("Merge mode does not fit the value type.", nameof(mergeMode));
        }

        if (maxValue is < 0 || (maxValue is not null && valueType != FeatureValueType.Limit))
        {
            throw new ArgumentOutOfRangeException(nameof(maxValue), "MaxValue is only valid for non-negative Integer features.");
        }

        ValueType = valueType;
        MergeMode = mergeMode;
        IntroducedInPhase = introducedInPhase >= 0
            ? introducedInPhase
            : throw new ArgumentOutOfRangeException(nameof(introducedInPhase));
        MaxValue = maxValue;
    }

    public string Key { get; private set; }

    public FeatureValueType ValueType { get; private set; }

    public MergeMode MergeMode { get; private set; }

    public int IntroducedInPhase { get; private set; }

    /// <summary>System-wide ceiling (for example channels.system_max = 20). Null means no ceiling.</summary>
    public long? MaxValue { get; private set; }

    /// <summary>Whether a plan or grant may store this value.</summary>
    public bool IsValidValue(long value)
    {
        if (ValueType == FeatureValueType.Flag)
        {
            return value is 0 or 1;
        }

        if (value == Unlimited)
        {
            return MaxValue is null;
        }

        return value >= 0 && (MaxValue is null || value <= MaxValue);
    }

    [GeneratedRegex(@"^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex KeyRegex();
}
