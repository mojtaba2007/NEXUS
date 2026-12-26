namespace Nexus.Application.Identity;

public sealed record AuthTokens(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);

public sealed record AuthResult(AuthTokens? Tokens)
{
    public bool Succeeded => Tokens is not null;

    public static AuthResult Failed() => new((AuthTokens?)null);
}

public enum OtpRequestStatus
{
    Sent,
    InvalidPhone,
    RateLimited,
}

public sealed record OtpRequestResult(OtpRequestStatus Status, TimeSpan? RetryAfter = null);

public sealed record UserProfile(Guid Id, string PhoneNumber);
