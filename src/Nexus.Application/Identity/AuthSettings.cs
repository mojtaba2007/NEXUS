namespace Nexus.Application.Identity;

/// <summary>
/// Authentication settings (configuration section "Auth"). Both keys are base64 strings of at least
/// 32 random bytes and must come from user-secrets or environment variables, never from source control.
/// </summary>
public sealed class AuthSettings
{
    public const string SectionName = "Auth";
    public const int MinimumKeyBytes = 32;

    public string JwtSigningKey { get; set; } = string.Empty;

    public string TokenHashKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = "nexus";

    public string Audience { get; set; } = "nexus-web";

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 30;

    public int OtpLifetimeSeconds { get; set; } = 120;

    public int OtpResendSeconds { get; set; } = 60;

    public int OtpMaxPerHour { get; set; } = 5;

    public int OtpMaxAttempts { get; set; } = 5;

    public byte[] GetJwtSigningKey() => Convert.FromBase64String(JwtSigningKey);

    public byte[] GetTokenHashKey() => Convert.FromBase64String(TokenHashKey);

    public bool IsValid() =>
        IsStrongKey(JwtSigningKey)
        && IsStrongKey(TokenHashKey)
        && !string.Equals(JwtSigningKey, TokenHashKey, StringComparison.Ordinal)
        && !string.IsNullOrWhiteSpace(Issuer)
        && !string.IsNullOrWhiteSpace(Audience)
        && AccessTokenMinutes > 0
        && RefreshTokenDays > 0
        && OtpLifetimeSeconds > 0
        && OtpResendSeconds >= 0
        && OtpMaxPerHour > 0
        && OtpMaxAttempts > 0;

    private static bool IsStrongKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var buffer = new byte[value.Length];
        return Convert.TryFromBase64String(value, buffer, out var written) && written >= MinimumKeyBytes;
    }
}
