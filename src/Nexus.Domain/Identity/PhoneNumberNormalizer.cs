using System.Text;

namespace Nexus.Domain.Identity;

/// <summary>Turns user-typed phone numbers into normalized E.164 (ADR-0009). Default region: Iran.</summary>
public static class PhoneNumberNormalizer
{
    /// <summary>Converts Persian and Arabic-Indic digits to Latin digits.</summary>
    public static string NormalizeDigits(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var builder = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            builder.Append(c switch
            {
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (c - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')),
                _ => c,
            });
        }

        return builder.ToString();
    }

    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var builder = new StringBuilder(input.Length);
        foreach (var c in NormalizeDigits(input))
        {
            if (!char.IsWhiteSpace(c) && c is not ('-' or '(' or ')' or '\u200c' or '\u200e' or '\u200f'))
            {
                builder.Append(c);
            }
        }

        var value = builder.ToString();
        if (value.StartsWith("00", StringComparison.Ordinal))
        {
            value = "+" + value[2..];
        }
        else if (value.Length == 11 && value.StartsWith("09", StringComparison.Ordinal))
        {
            value = "+98" + value[1..];
        }
        else if (value.Length == 10 && value.StartsWith('9'))
        {
            value = "+98" + value;
        }
        else if (value.Length == 12 && value.StartsWith("98", StringComparison.Ordinal))
        {
            value = "+" + value;
        }

        if (!PhoneNumberFormat.IsValid(value))
        {
            return false;
        }

        normalized = value;
        return true;
    }
}
