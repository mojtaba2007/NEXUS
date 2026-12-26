using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Nexus.Application.Abstractions;
using Nexus.Application.Identity;

namespace Nexus.Infrastructure.Authentication;

internal sealed class JwtAccessTokenIssuer(AuthSettings settings) : IAccessTokenIssuer
{
    private readonly SigningCredentials credentials =
        new(new SymmetricSecurityKey(settings.GetJwtSigningKey()), SecurityAlgorithms.HmacSha256);

    private readonly JsonWebTokenHandler handler = new();

    public string Issue(Guid userId, DateTimeOffset nowUtc)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())]),
            IssuedAt = nowUtc.UtcDateTime,
            NotBefore = nowUtc.UtcDateTime,
            Expires = nowUtc.AddMinutes(settings.AccessTokenMinutes).UtcDateTime,
            SigningCredentials = credentials,
        };

        return handler.CreateToken(descriptor);
    }
}
