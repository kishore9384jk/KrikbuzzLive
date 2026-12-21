using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using KrikbuzzLive.API.Configuration;
using KrikbuzzLive.API.Models;
using KrikbuzzLive.API.Security.KeyManagement;
using KrikbuzzLive.API.Services.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace KrikbuzzLive.API.Services.Implementations;

public class JwtTokenService : IJwtTokenService
{
    private readonly RsaKeyProvider _keyProvider;
    private readonly JwtSettings _settings;

    public JwtTokenService(
        RsaKeyProvider keyProvider,
        IOptions<JwtSettings> settings)
    {
        _keyProvider = keyProvider;
        _settings = settings.Value;
    }

    public string GenerateAccessToken(
        ApplicationUser user,
        IList<string> roles)
    {
        var now = DateTime.UtcNow;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email!),
            new(JwtRegisteredClaimNames.Name, user.Name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat,
                new DateTimeOffset(now).ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64)
        };

        claims.AddRange(
            roles.Select(role => new Claim("role", role)));

        var credentials = new SigningCredentials(
            _keyProvider.SigningKey,
            SecurityAlgorithms.RsaSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now,
            expires: now.AddMinutes(_settings.AccessTokenMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}