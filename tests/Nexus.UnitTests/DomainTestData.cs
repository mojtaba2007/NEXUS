namespace Nexus.UnitTests;

internal static class DomainTestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    public const string ValidPhone = "+989121234567";

    public static byte[] Hash() => new byte[32];
}
