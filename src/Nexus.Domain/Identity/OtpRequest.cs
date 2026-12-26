using Nexus.Domain.Shared;

namespace Nexus.Domain.Identity;

/// <summary>A one-time login code request. Only a keyed hash of the code is stored, never the code itself.</summary>
public sealed class OtpRequest
{
    public OtpRequest(
        Guid id,
        string phoneNumber,
        byte[] codeHash,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        Id = Ensure.NotEmpty(id);
        PhoneNumber = PhoneNumberFormat.IsValid(phoneNumber)
            ? phoneNumber
            : throw new ArgumentException("Phone number must be normalized E.164.", nameof(phoneNumber));
        CodeHash = Ensure.Sha256Hash(codeHash);
        CreatedAtUtc = Ensure.Utc(createdAtUtc);
        ExpiresAtUtc = Ensure.Utc(expiresAtUtc);

        if (ExpiresAtUtc <= CreatedAtUtc)
        {
            throw new ArgumentException("Expiry must be after creation.", nameof(expiresAtUtc));
        }
    }

    public Guid Id { get; private set; }

    public string PhoneNumber { get; private set; }

    public byte[] CodeHash { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public int AttemptCount { get; private set; }

    public DateTimeOffset? ConsumedAtUtc { get; private set; }
}
