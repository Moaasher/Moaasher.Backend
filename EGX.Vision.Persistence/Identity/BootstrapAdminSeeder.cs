using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EGX.Vision.Persistence.Identity;

public sealed class BootstrapAdminSeeder : IHostedService
{
    private static readonly string[] RequiredRoles = ["Admin", "Investor"];

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<BootstrapAdminOptions> _options;
    private readonly ILogger<BootstrapAdminSeeder> _logger;

    public BootstrapAdminSeeder(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<BootstrapAdminOptions> options,
        ILogger<BootstrapAdminSeeder> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        foreach (var roleName in RequiredRoles)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not seed the '{roleName}' role: {FormatErrors(roleResult.Errors)}");
            }
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        if ((await userManager.GetUsersInRoleAsync("Admin")).Count > 0)
        {
            return;
        }

        var bootstrapAdmin = _options.CurrentValue;
        var normalizedEmail = bootstrapAdmin.Email.Trim();
        var existingUser = await userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            throw new InvalidOperationException(
                "Bootstrap admin email already belongs to a user without the Admin role.");
        }

        var dbContext = services.GetRequiredService<AppDbContext>();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var admin = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                Email = normalizedEmail,
                UserName = normalizedEmail,
                FullName = bootstrapAdmin.FullName.Trim(),
                EmailConfirmed = true,
                CreatedAt = DateTimeOffset.UtcNow
            };

            var createResult = await userManager.CreateAsync(admin, bootstrapAdmin.Password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create the bootstrap admin: {FormatErrors(createResult.Errors)}");
            }

            var roleResult = await userManager.AddToRoleAsync(admin, "Admin");
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not assign the bootstrap admin role: {FormatErrors(roleResult.Errors)}");
            }

            await transaction.CommitAsync(cancellationToken);
            _logger.LogInformation("Bootstrap admin user was created successfully.");
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private static string FormatErrors(IEnumerable<IdentityError> errors)
    {
        return string.Join("; ", errors.Select(error => error.Description));
    }
}
