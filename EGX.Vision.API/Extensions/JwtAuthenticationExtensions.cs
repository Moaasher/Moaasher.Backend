using System.Security.Claims;
using System.Text;
using EGX.Vision.Infrastructure.Auth;
using EGX.Vision.Application.Common.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EGX.Vision.API.Extensions;

public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((jwtBearerOptions, configuredJwtOptions) =>
            {
                var jwtOptions = configuredJwtOptions.Value;
                jwtBearerOptions.MapInboundClaims = false;
                jwtBearerOptions.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                    ValidateLifetime = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };
                jwtBearerOptions.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;
                        if (!Guid.TryParse(principal?.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId)
                            || !Guid.TryParse(principal?.FindFirstValue(JwtRegisteredClaimNames.Sid), out var sessionId)
                            || string.IsNullOrWhiteSpace(principal?.FindFirstValue("security_stamp")))
                        {
                            context.Fail("The access token is missing required session claims.");
                            return;
                        }

                        var identity = context.HttpContext.RequestServices.GetRequiredService<IIdentityService>();
                        var refreshTokens = context.HttpContext.RequestServices.GetRequiredService<IRefreshTokenStore>();
                        var timeProvider = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
                        var securityStamp = principal!.FindFirstValue("security_stamp")!;
                        if (!await identity.IsAccessTokenCurrentAsync(
                                userId,
                                securityStamp,
                                context.HttpContext.RequestAborted)
                            || !await refreshTokens.IsSessionActiveAsync(
                                userId,
                                sessionId,
                                timeProvider.GetUtcNow(),
                                context.HttpContext.RequestAborted))
                        {
                            context.Fail("The access token session has ended.");
                        }
                    }
                };
            });

        return services;
    }
}
