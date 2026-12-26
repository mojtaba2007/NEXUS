using Nexus.Domain.Identity;
using Xunit;

namespace Nexus.UnitTests;

public sealed class IdentityTests
{
    [Fact]
    public void User_accepts_normalized_phone_number()
    {
        var user = new User(Guid.CreateVersion7(), DomainTestData.ValidPhone, DomainTestData.Now);

        Assert.Equal(DomainTestData.ValidPhone, user.PhoneNumber);
    }

    [Theory]
    [InlineData("09121234567")]
    [InlineData("+0121234567")]
    [InlineData("+98 912 123 4567")]
    [InlineData("+98912")]
    [InlineData("+9891212345678901")]
    [InlineData("")]
    public void User_rejects_phone_numbers_that_are_not_e164(string phone)
    {
        Assert.Throws<ArgumentException>(() => _ = new User(Guid.CreateVersion7(), phone, DomainTestData.Now));
    }

    [Fact]
    public void User_rejects_empty_id_and_non_utc_time()
    {
        Assert.Throws<ArgumentException>(() => _ = new User(Guid.Empty, DomainTestData.ValidPhone, DomainTestData.Now));

        var tehranTime = new DateTimeOffset(2026, 12, 12, 13, 30, 0, TimeSpan.FromHours(3.5));
        Assert.Throws<ArgumentException>(() => _ = new User(Guid.CreateVersion7(), DomainTestData.ValidPhone, tehranTime));
    }

    [Fact]
    public void OtpRequest_requires_sha256_sized_hash_and_expiry_after_creation()
    {
        var id = Guid.CreateVersion7();
        var expires = DomainTestData.Now.AddMinutes(2);

        Assert.Throws<ArgumentException>(
            () => _ = new OtpRequest(id, DomainTestData.ValidPhone, new byte[16], DomainTestData.Now, expires));
        Assert.Throws<ArgumentException>(
            () => _ = new OtpRequest(id, DomainTestData.ValidPhone, DomainTestData.Hash(), DomainTestData.Now, DomainTestData.Now));

        var otp = new OtpRequest(id, DomainTestData.ValidPhone, DomainTestData.Hash(), DomainTestData.Now, expires);
        Assert.Equal(0, otp.AttemptCount);
        Assert.Null(otp.ConsumedAtUtc);
    }

    [Fact]
    public void RefreshToken_requires_hash_and_expiry_after_creation()
    {
        var id = Guid.CreateVersion7();
        var user = Guid.CreateVersion7();
        var family = Guid.CreateVersion7();
        var expires = DomainTestData.Now.AddDays(30);

        Assert.Throws<ArgumentException>(
            () => _ = new RefreshToken(id, user, family, new byte[31], DomainTestData.Now, expires));
        Assert.Throws<ArgumentException>(
            () => _ = new RefreshToken(id, user, family, DomainTestData.Hash(), DomainTestData.Now, DomainTestData.Now.AddSeconds(-1)));

        var token = new RefreshToken(id, user, family, DomainTestData.Hash(), DomainTestData.Now, expires);
        Assert.Null(token.RevokedAtUtc);
    }
}
