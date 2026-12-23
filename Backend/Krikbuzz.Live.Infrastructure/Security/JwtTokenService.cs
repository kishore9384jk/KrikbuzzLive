using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Krikbuzz.Live.Infrastructure.Security;

public class JwtTokenService(KeyRing ring, IOptions<JwtOptions> options) : IJwtTokenService
{
    public (string Token, DateTime ExpiresAt) Create(User user)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(options.Value.AccessTokenMinutes);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Value.Issuer,
            Audience = options.Value.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = ring.Signing, // puts kid in the header
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", user.Id.ToString()), new Claim("name", user.Name),
                new Claim("role", user.Role), new Claim("jti", Guid.NewGuid().ToString("N"))
            ])
        });
        return (token, expires);
    }
}

