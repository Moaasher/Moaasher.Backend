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
        services.AddSingleton<IValidateOptions<BrevoOptions>, BrevoOptionsValidator>();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddSingleton<IValidateOptions<AuthLinkOptions>>(_ => new AuthLinkOptionsValidator(isDevelopment));
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName).ValidateOnStart();
        services.AddOptions<AuthLinkOptions>().BindConfiguration(AuthLinkOptions.SectionName).ValidateOnStart();

        var hasBrevoApiKey = !string.IsNullOrWhiteSpace(
            configuration[$"{BrevoOptions.SectionName}:ApiKey"]);
        if (!isDevelopment || hasBrevoApiKey)
        {
            services.AddOptions<BrevoOptions>()
                .BindConfiguration(BrevoOptions.SectionName)
                .ValidateOnStart();
        }

        services.AddScoped<ITokenService, JwtTokenService>();
        if (isDevelopment && !hasBrevoApiKey)
        {
            services.AddSingleton<IEmailSender, LoggingEmailSender>();
        }
        else
        {
            services.AddHttpClient<IEmailSender, BrevoEmailSender>((_, client) =>
            {
                client.BaseAddress = new Uri("https://api.brevo.com/");
                client.Timeout = TimeSpan.FromSeconds(15);
            });
        }

        return services;
    }
}
