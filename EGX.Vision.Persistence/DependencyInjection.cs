using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Persistence.Identity;
using EGX.Vision.Persistence.Repositories;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EGX.Vision.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention());

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
                options.Tokens.EmailConfirmationTokenProvider =
                    EmailConfirmationTokenProvider<ApplicationUser>.ProviderName;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddTokenProvider<EmailConfirmationTokenProvider<ApplicationUser>>(
                EmailConfirmationTokenProvider<ApplicationUser>.ProviderName);

        services.Configure<DataProtectionTokenProviderOptions>(options =>
        {
            options.TokenLifespan = TimeSpan.FromHours(1);
        });
        services.Configure<EmailConfirmationTokenProviderOptions>(options =>
        {
            options.Name = "EmailConfirmationTokenProvider";
            options.TokenLifespan = TimeSpan.FromHours(24);
        });

        services.AddOptions<BootstrapAdminOptions>();
        services.AddSingleton<
            IValidateOptions<BootstrapAdminOptions>,
            BootstrapAdminOptionsValidator>();
        services.AddHostedService<BootstrapAdminSeeder>();

        services.AddScoped<
            IDailyPriceImportRepository,
            EfDailyPriceImportRepository>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IRefreshTokenStore, EfRefreshTokenStore>();

        return services;
    }
}
