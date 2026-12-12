using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Application.Features.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class JwtTokenService : ITokenService
{
    private readonly IOptions<JwtOptions> _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options;
    }

    public string CreateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
            .TrimEnd('=')
            .Replace(
                '+',
                '-')
            .Replace(
                '/',
                '_');
    }

    public TokenPair Create(
        IdentityUserData user,
        IEnumerable<string> roles,
        string refreshToken,
        DateTimeOffset now,
        DateTimeOffset? sessionExpiresAt,
        Guid sessionId)
    {
        var settings = _options.Value;
        var expires = now.AddMinutes(settings.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Sid, sessionId.ToString()),
            new Claim("security_stamp", user.SecurityStamp)
        };
        claims.AddRange(roles.Select(
            role => new Claim(
                ClaimTypes.Role,
                role)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256)
        };
        var access = new JsonWebTokenHandler
        {
            MapInboundClaims = false
        }.CreateToken(descriptor);
        var absoluteSessionExpiry = sessionExpiresAt
            ?? now.AddDays(settings.RefreshTokenAbsoluteDays);
        var refreshExpiry = Min(
            now.AddDays(settings.RefreshTokenIdleDays),
            absoluteSessionExpiry);
        return new TokenPair(
            access,
            expires,
            refreshToken,
            refreshExpiry)
        {
            SessionExpiresAt = absoluteSessionExpiry
        };
    }

    private static DateTimeOffset Min(
        DateTimeOffset left,
        DateTimeOffset right)
    {
        return left <= right ? left : right;
    }
}
