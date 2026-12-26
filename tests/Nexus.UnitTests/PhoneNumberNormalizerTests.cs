using Nexus.Domain.Identity;
using Xunit;

namespace Nexus.UnitTests;

public sealed class PhoneNumberNormalizerTests
{
    [Theory]
    [InlineData("09121234567", "+989121234567")]
    [InlineData("9121234567", "+989121234567")]
    [InlineData("989121234567", "+989121234567")]
    [InlineData("+989121234567", "+989121234567")]
    [InlineData("00989121234567", "+989121234567")]
    [InlineData("۰۹۱۲۱۲۳۴۵۶۷", "+989121234567")]
    [InlineData("٠٩١٢١٢٣٤٥٦٧", "+989121234567")]
    [InlineData(" 0912 123-4567 ", "+989121234567")]
    [InlineData("+14155552671", "+14155552671")]
    public void Valid_inputs_are_normalized_to_e164(string input, string expected)
    {
        Assert.True(PhoneNumberNormalizer.TryNormalize(input, out var normalized));
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("0812123456")]
    [InlineData("abc")]
    [InlineData("+0121234567")]
    public void Invalid_inputs_are_rejected(string input)
    {
        Assert.False(PhoneNumberNormalizer.TryNormalize(input, out var normalized));
        Assert.Equal(string.Empty, normalized);
    }

    [Fact]
    public void Null_is_rejected()
    {
        Assert.False(PhoneNumberNormalizer.TryNormalize(null, out _));
    }
}
