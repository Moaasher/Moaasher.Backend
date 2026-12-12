using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Infrastructure.Auth;
using EGX.Vision.Infrastructure.Email;
using EGX.Vision.Infrastructure.MarketData.Importers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EGX.Vision.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment = false)
    {
        services.AddScoped<IPriceImporter, CsvPriceImporter>();
        services.AddSingleton<LoginAttemptThrottler>();
        services.AddSingleton<EmailRequestThrottler>();
        services.AddHostedService<ThrottlerCleanupService>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IAuthEmailService, AuthEmailService>();
        services.AddHostedService<RefreshTokenCleanupService>();
        services.AddSingleton<PasswordResetEmailQueue>();
        services.AddSingleton<IPasswordResetEmailQueue>(
            serviceProvider => serviceProvider.GetRequiredService<PasswordResetEmailQueue>());
        services.AddSingleton<IRegistrationNoticeQueue>(
            serviceProvider => serviceProvider.GetRequiredService<PasswordResetEmailQueue>());
        services.AddHostedService<PasswordResetEmailQueue>(
            serviceProvider => serviceProvider.GetRequiredService<PasswordResetEmailQueue>());
        services.AddSingleton<IValidateOptions<ResendOptions>, ResendOptionsValidator>();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddSingleton<IValidateOptions<AuthLinkOptions>>(_ => new AuthLinkOptionsValidator(isDevelopment));
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName).ValidateOnStart();
        services.AddOptions<AuthLinkOptions>().BindConfiguration(AuthLinkOptions.SectionName).ValidateOnStart();
        if (!isDevelopment)
        {
            services.AddOptions<ResendOptions>().BindConfiguration(ResendOptions.SectionName).ValidateOnStart();
        }

        services.AddScoped<ITokenService, JwtTokenService>();
        if (isDevelopment)
        {
            services.AddSingleton<IEmailSender, LoggingEmailSender>();
        }
        else
        {
            services.AddHttpClient<IEmailSender, ResendEmailSender>((serviceProvider, client) =>
            {
                var resendOptions = serviceProvider
                    .GetRequiredService<IOptions<ResendOptions>>()
                    .Value;
                client.BaseAddress = new Uri("https://api.resend.com/");
                client.Timeout = TimeSpan.FromSeconds(15);
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue(
                        "Bearer",
                        resendOptions.ApiKey);
            });
        }

        return services;
    }
}
