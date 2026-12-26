using Nexus.Domain.Shared;

namespace Nexus.Domain.Identity;

/// <summary>
/// A refresh token record. Only a hash is stored. Rotation keeps the same <see cref="FamilyId"/>,
/// so reuse of a revoked token can revoke the whole family.
/// </summary>
public sealed class RefreshToken
{
    public RefreshToken(
        Guid id,
        Guid userId,
        Guid familyId,
        byte[] tokenHash,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        Id = Ensure.NotEmpty(id);
        UserId = Ensure.NotEmpty(userId);
        FamilyId = Ensure.NotEmpty(familyId);
        TokenHash = Ensure.Sha256Hash(tokenHash);
        CreatedAtUtc = Ensure.Utc(createdAtUtc);
        ExpiresAtUtc = Ensure.Utc(expiresAtUtc);

        if (ExpiresAtUtc <= CreatedAtUtc)
        {
            throw new ArgumentException("Expiry must be after creation.", nameof(expiresAtUtc));
        }
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid FamilyId { get; private set; }

    public byte[] TokenHash { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }
}
