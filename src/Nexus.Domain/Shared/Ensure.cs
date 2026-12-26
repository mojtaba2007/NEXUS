using System.Runtime.CompilerServices;

namespace Nexus.Domain.Shared;

internal static class Ensure
{
    public static Guid NotEmpty(Guid value, [CallerArgumentExpression(nameof(value))] string? name = null) =>
        value != Guid.Empty
            ? value
            : throw new ArgumentException("Value must not be an empty GUID.", name);

    public static DateTimeOffset Utc(DateTimeOffset value, [CallerArgumentExpression(nameof(value))] string? name = null) =>
        value.Offset == TimeSpan.Zero
            ? value
            : throw new ArgumentException("Time must be UTC (zero offset).", name);

    public static string Text(string? value, int maxLength, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);

        return value.Length <= maxLength
            ? value
            : throw new ArgumentException($"Text must be at most {maxLength} characters.", name);
    }

    public static byte[] Sha256Hash(byte[]? value, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        ArgumentNullException.ThrowIfNull(value, name);

        return value.Length == HashLength
            ? value
            : throw new ArgumentException($"Hash must be exactly {HashLength} bytes.", name);
    }

    public const int HashLength = 32;
}
