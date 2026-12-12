using System.Security.Claims;
using System.Text;
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Infrastructure.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EGX.Vision.Infrastructure.Tests.Identity;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public async Task Create_ProducesTokenWhoseSubjectAndRoleClaimsCanBeRead()
    {
        const string issuer = "EGX.Vision.Tests";
        const string audience = "EGX.Vision.Tests.Client";
        const string signingKey = "test-signing-key-that-is-at-least-32-characters-long";
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var service = new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = issuer,
            Audience = audience,
            SigningKey = signingKey
        }));

        var pair = service.Create(
            new IdentityUserData(userId, "admin@example.com", "Admin", true, "test-security-stamp"),
            ["Admin"],
            "refresh",
            now,
            null,
            Guid.NewGuid());
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            pair.AccessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            });

        Assert.True(result.IsValid, result.Exception?.ToString());
        Assert.Equal(userId.ToString(), result.ClaimsIdentity?.FindFirst("sub")?.Value);
        Assert.Equal("test-security-stamp", result.ClaimsIdentity?.FindFirst("security_stamp")?.Value);
        Assert.True(result.ClaimsIdentity?.HasClaim(ClaimTypes.Role, "Admin"));
    }
}
