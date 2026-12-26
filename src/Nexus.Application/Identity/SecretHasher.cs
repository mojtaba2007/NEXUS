using System.Security.Cryptography;
using System.Text;

namespace Nexus.Application.Identity;

/// <summary>Keyed hashes (HMAC-SHA-256) for OTP codes and refresh tokens, with domain separation.</summary>
internal sealed class SecretHasher(byte[] key)
{
    public byte[] HashOtp(string phoneNumber, string code) => Hash($"otp:{phoneNumber}:{code}");

    public byte[] HashRefreshToken(string token) => Hash($"rt:{token}");

    private byte[] Hash(string value) => HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(value));
}
