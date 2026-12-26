using Nexus.Domain.Shared;

namespace Nexus.Domain.Identity;

public sealed class User
{
    public User(Guid id, string phoneNumber, DateTimeOffset createdAtUtc)
    {
        Id = Ensure.NotEmpty(id);
        PhoneNumber = PhoneNumberFormat.IsValid(phoneNumber)
            ? phoneNumber
            : throw new ArgumentException(
                "Phone number must be normalized E.164, for example +989121234567.",
                nameof(phoneNumber));
        CreatedAtUtc = Ensure.Utc(createdAtUtc);
    }

    public Guid Id { get; private set; }

    public string PhoneNumber { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }
}
