using System.Threading.RateLimiting;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

namespace EGX.Vision.API.Extensions;

public static class AuthRateLimitingExtensions
{
    public static IServiceCollection AddAuthRateLimiting(
        this IServiceCollection services)
    {
        services.AddRateLimiter(rateLimiterOptions =>
        {
            rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            rateLimiterOptions.AddPolicy(
                "auth-login",
                context => IpPolicy(
                    context,
                    5,
                    TimeSpan.FromMinutes(1)));
            rateLimiterOptions.AddPolicy(
                "auth-refresh",
                context => IpPolicy(
                    context,
                    10,
                    TimeSpan.FromMinutes(1)));
            rateLimiterOptions.AddPolicy(
                "auth-logout",
                context => IpPolicy(
                    context,
                    10,
                    TimeSpan.FromMinutes(1)));
            rateLimiterOptions.AddPolicy(
                "auth-register",
                context => IpPolicy(
                    context,
                    5,
                    TimeSpan.FromMinutes(10)));
            rateLimiterOptions.AddPolicy(
                "auth-confirm-email",
                context => IpPolicy(
                    context,
                    10,
                    TimeSpan.FromMinutes(15)));
            rateLimiterOptions.AddPolicy(
                "auth-resend-confirmation",
                context => IpPolicy(
                    context,
                    3,
                    TimeSpan.FromMinutes(15)));
            rateLimiterOptions.AddPolicy(
                "auth-forgot-password",
                context => IpPolicy(
                    context,
                    3,
                    TimeSpan.FromMinutes(15)));
            rateLimiterOptions.AddPolicy(
                "auth-reset-password",
                context => IpPolicy(
                    context,
                    5,
                    TimeSpan.FromMinutes(15)));
        });

        return services;
    }

    public static IServiceCollection AddTrustedForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var trusted = configuration.GetSection("ForwardedHeaders:TrustedProxies").Get<string[]>() ?? [];
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            if (trusted.Length == 0)
            {
                options.ForwardedHeaders = ForwardedHeaders.None;
                return;
            }
            foreach (var address in trusted.Select(IPAddress.Parse)) options.KnownProxies.Add(address);
        });
        return services;
    }

    private static RateLimitPartition<string> IpPolicy(
        HttpContext context,
        int limit,
        TimeSpan window)
    {
        return RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = window,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    }
}
