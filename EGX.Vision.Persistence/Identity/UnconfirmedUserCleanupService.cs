using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Persistence.Identity;

public sealed class UnconfirmedUserCleanupService(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<UnconfirmedUserCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var threshold = timeProvider.GetUtcNow().AddHours(-24);
                var removed = await users.Users.Where(user => !user.EmailConfirmed && user.CreatedAt < threshold).ExecuteDeleteAsync(stoppingToken);
                if (removed > 0) logger.LogInformation("Expired unconfirmed accounts were removed. Count: {Count}.", removed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError("Unconfirmed account cleanup failed. Failure type: {FailureType}.", exception.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
