using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Nexus.Application.Abstractions;
using Nexus.Domain.Identity;

namespace Nexus.Application.Identity;

/// <summary>Phone + OTP login, access tokens and rotating refresh tokens (ADR-0003, ADR-0004).</summary>
public sealed class AuthService(
    IApplicationDbContext db,
    IOtpSender otpSender,
    IAccessTokenIssuer accessTokens,
    AuthSettings settings,
    TimeProvider clock)
{
    private const int OtpDigits = 6;

    private readonly SecretHasher hasher = new(settings.GetTokenHashKey());

    public async Task<OtpRequestResult> RequestOtpAsync(string? phoneNumber, CancellationToken cancellationToken)
    {
        if (!PhoneNumberNormalizer.TryNormalize(phoneNumber, out var phone))
        {
            return new OtpRequestResult(OtpRequestStatus.InvalidPhone);
        }

        var now = clock.GetUtcNow();
        var windowStart = now.AddHours(-1);
        var recent = await db.OtpRequests
            .Where(otp => otp.PhoneNumber == phone && otp.CreatedAtUtc > windowStart)
            .OrderByDescending(otp => otp.CreatedAtUtc)
            .Select(otp => otp.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        if (recent.Count >= settings.OtpMaxPerHour)
        {
            return new OtpRequestResult(OtpRequestStatus.RateLimited, recent[^1].AddHours(1) - now);
        }

        if (recent.Count > 0)
        {
            var wait = TimeSpan.FromSeconds(settings.OtpResendSeconds) - (now - recent[0]);
            if (wait > TimeSpan.Zero)
            {
                return new OtpRequestResult(OtpRequestStatus.RateLimited, wait);
            }
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D" + OtpDigits, CultureInfo.InvariantCulture);
        db.OtpRequests.Add(new OtpRequest(
            Guid.CreateVersion7(),
            phone,
            hasher.HashOtp(phone, code),
            now,
            now.AddSeconds(settings.OtpLifetimeSeconds)));
        await db.SaveChangesAsync(cancellationToken);

        await otpSender.SendAsync(phone, code, cancellationToken);
        return new OtpRequestResult(OtpRequestStatus.Sent);
    }

    public async Task<AuthResult> VerifyOtpAsync(string? phoneNumber, string? code, CancellationToken cancellationToken)
    {
        var digits = code is null ? string.Empty : PhoneNumberNormalizer.NormalizeDigits(code.Trim());
        if (!PhoneNumberNormalizer.TryNormalize(phoneNumber, out var phone)
            || digits.Length != OtpDigits
            || !digits.All(char.IsAsciiDigit))
        {
            return AuthResult.Failed();
        }

        var now = clock.GetUtcNow();
        var otp = await db.OtpRequests
            .Where(request => request.PhoneNumber == phone && request.ConsumedAtUtc == null && request.ExpiresAtUtc > now)
            .OrderByDescending(request => request.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (otp is null || otp.AttemptCount >= settings.OtpMaxAttempts)
        {
            return AuthResult.Failed();
        }

        var otpId = otp.Id;
        if (!CryptographicOperations.FixedTimeEquals(hasher.HashOtp(phone, digits), otp.CodeHash))
        {
            await db.OtpRequests
                .Where(request => request.Id == otpId)
                .ExecuteUpdateAsync(set => set.SetProperty(request => request.AttemptCount, request => request.AttemptCount + 1), cancellationToken);
            return AuthResult.Failed();
        }

        // Atomic: only one concurrent request can consume the code.
        var consumed = await db.OtpRequests
            .Where(request => request.Id == otpId && request.ConsumedAtUtc == null)
            .ExecuteUpdateAsync(set => set.SetProperty(request => request.ConsumedAtUtc, now), cancellationToken);
        if (consumed == 0)
        {
            return AuthResult.Failed();
        }

        var user = await db.Users.FirstOrDefaultAsync(candidate => candidate.PhoneNumber == phone, cancellationToken);
        if (user is null)
        {
            user = new User(Guid.CreateVersion7(), phone, now);
            db.Users.Add(user);
        }

        var tokens = CreateSession(user.Id, Guid.CreateVersion7(), now);
        await db.SaveChangesAsync(cancellationToken);
        return new AuthResult(tokens);
    }

    public async Task<AuthResult> RefreshAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return AuthResult.Failed();
        }

        var now = clock.GetUtcNow();
        var hash = hasher.HashRefreshToken(refreshToken);
        var token = await db.RefreshTokens.FirstOrDefaultAsync(candidate => candidate.TokenHash == hash, cancellationToken);
        if (token is null)
        {
            return AuthResult.Failed();
        }

        var tokenId = token.Id;
        var familyId = token.FamilyId;

        // A revoked token being presented again means it may have been stolen: revoke the whole family.
        if (token.RevokedAtUtc is not null)
        {
            await RevokeFamilyAsync(familyId, now, cancellationToken);
            return AuthResult.Failed();
        }

        if (token.ExpiresAtUtc <= now)
        {
            return AuthResult.Failed();
        }

        var revoked = await db.RefreshTokens
            .Where(candidate => candidate.Id == tokenId && candidate.RevokedAtUtc == null)
            .ExecuteUpdateAsync(set => set.SetProperty(candidate => candidate.RevokedAtUtc, now), cancellationToken);
        if (revoked == 0)
        {
            await RevokeFamilyAsync(familyId, now, cancellationToken);
            return AuthResult.Failed();
        }

        var tokens = CreateSession(token.UserId, familyId, now);
        await db.SaveChangesAsync(cancellationToken);
        return new AuthResult(tokens);
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return;
        }

        var hash = hasher.HashRefreshToken(refreshToken);
        var familyId = await db.RefreshTokens
            .Where(candidate => candidate.TokenHash == hash)
            .Select(candidate => (Guid?)candidate.FamilyId)
            .FirstOrDefaultAsync(cancellationToken);

        if (familyId is not null)
        {
            await RevokeFamilyAsync(familyId.Value, clock.GetUtcNow(), cancellationToken);
        }
    }

    public Task<UserProfile?> GetProfileAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users
            .Where(user => user.Id == userId)
            .Select(user => new UserProfile(user.Id, user.PhoneNumber))
            .FirstOrDefaultAsync(cancellationToken);

    private AuthTokens CreateSession(Guid userId, Guid familyId, DateTimeOffset now)
    {
        var rawToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var refreshToken = new RefreshToken(
            Guid.CreateVersion7(),
            userId,
            familyId,
            hasher.HashRefreshToken(rawToken),
            now,
            now.AddDays(settings.RefreshTokenDays));
        db.RefreshTokens.Add(refreshToken);

        return new AuthTokens(
            accessTokens.Issue(userId, now),
            now.AddMinutes(settings.AccessTokenMinutes),
            rawToken,
            refreshToken.ExpiresAtUtc);
    }

    private Task<int> RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.RefreshTokens
            .Where(candidate => candidate.FamilyId == familyId && candidate.RevokedAtUtc == null)
            .ExecuteUpdateAsync(set => set.SetProperty(candidate => candidate.RevokedAtUtc, now), cancellationToken);
}
