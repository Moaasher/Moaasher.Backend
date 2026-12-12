using EGX.Vision.Application.Common.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class RefreshTokenCleanupService : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(6);
    private static readonly TimeSpan RetentionPeriod = TimeSpan.FromDays(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RefreshTokenCleanupService> _logger;

    public RefreshTokenCleanupService(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        ILogger<RefreshTokenCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var tokenStore = scope.ServiceProvider.GetRequiredService<IRefreshTokenStore>();
                var expiresBefore = _timeProvider.GetUtcNow().Subtract(RetentionPeriod);
                var deletedCount = await tokenStore.DeleteExpiredAsync(
                    expiresBefore,
                    stoppingToken);

                if (deletedCount > 0)
                {
                    _logger.LogInformation(
                        "Removed {DeletedCount} expired refresh tokens.",
                        deletedCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to clean up expired refresh tokens.");
            }

            await Task.Delay(
                CleanupInterval,
                _timeProvider,
                stoppingToken);
        }
    }
}
