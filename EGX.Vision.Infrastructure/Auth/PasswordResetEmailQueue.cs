using System.Threading.Channels;
using EGX.Vision.Application.Common.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class PasswordResetEmailQueue : BackgroundService, IPasswordResetEmailQueue
{
    private const int Capacity = 256;

    private readonly Channel<string> _queue = Channel.CreateBounded<string>(
        new BoundedChannelOptions(Capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PasswordResetEmailQueue> _logger;

    public PasswordResetEmailQueue(
        IServiceScopeFactory scopeFactory,
        ILogger<PasswordResetEmailQueue> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public ValueTask EnqueueAsync(string email, CancellationToken cancellationToken)
    {
        return _queue.Writer.WriteAsync(email, cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessAsync(email, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    "Failed to process a password-reset email. Failure type: {FailureType}.",
                    exception.GetType().Name);
            }
        }
    }

    private async Task ProcessAsync(string email, CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var authEmails = scope.ServiceProvider.GetRequiredService<IAuthEmailService>();
        var token = await identity.GeneratePasswordResetTokenAsync(email, cancellationToken);
        if (token is null)
        {
            return;
        }

        await authEmails.SendPasswordResetAsync(email, token, cancellationToken);
    }
}
