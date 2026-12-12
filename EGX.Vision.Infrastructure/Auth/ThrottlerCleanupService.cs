using Microsoft.Extensions.Hosting;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class ThrottlerCleanupService(
    LoginAttemptThrottler login,
    EmailRequestThrottler email) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            login.RemoveExpired();
            email.RemoveExpired();
        }
    }
}
