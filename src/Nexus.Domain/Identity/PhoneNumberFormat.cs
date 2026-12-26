using System.Text.RegularExpressions;

namespace Nexus.Domain.Identity;

/// <summary>Phone numbers are stored in normalized E.164 form, for example +989121234567.</summary>
public static partial class PhoneNumberFormat
{
    /// <summary>Pattern valid in both .NET and PostgreSQL (used by the database check constraint).</summary>
    public const string Pattern = @"^\+[1-9][0-9]{7,14}$";

    public static bool IsValid(string? value) =>
        value is not null && E164Regex().IsMatch(value);

    [GeneratedRegex(Pattern, RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex E164Regex();
}
