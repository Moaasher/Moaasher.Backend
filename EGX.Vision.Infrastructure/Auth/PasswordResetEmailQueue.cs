using System.Threading.Channels;
using EGX.Vision.Application.Common.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class PasswordResetEmailQueue : BackgroundService, IPasswordResetEmailQueue, IRegistrationNoticeQueue
{
    private const int Capacity = 256;

    private readonly Channel<AuthEmailJob> _queue = Channel.CreateBounded<AuthEmailJob>(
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
        TryEnqueue(new AuthEmailJob(email, AuthEmailJobType.PasswordReset));
        return ValueTask.CompletedTask;
    }

    public ValueTask EnqueueRegistrationNoticeAsync(string email, CancellationToken cancellationToken)
    {
        TryEnqueue(new AuthEmailJob(email, AuthEmailJobType.RegistrationNotice));
        return ValueTask.CompletedTask;
    }

    public ValueTask EnqueueConfirmationAsync(string email, CancellationToken cancellationToken)
    {
        TryEnqueue(new AuthEmailJob(email, AuthEmailJobType.Confirmation));
        return ValueTask.CompletedTask;
    }

    private void TryEnqueue(AuthEmailJob job)
    {
        if (!_queue.Writer.TryWrite(job))
            _logger.LogWarning("Authentication email job dropped because the in-memory queue is full or stopping. JobType: {JobType}; JobId: {JobId}.", job.Type, job.Id);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessAsync(job, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    "Failed to process an authentication email. Failure type: {FailureType}.",
                    exception.GetType().Name);
            }
        }
    }

    private async Task ProcessAsync(AuthEmailJob job, CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var emailCodes = scope.ServiceProvider.GetRequiredService<IEmailCodeService>();
        var authEmails = scope.ServiceProvider.GetRequiredService<IAuthEmailService>();
        var user = await identity.FindByEmailAsync(job.Email, cancellationToken);
        if (user is null)
            return;

        if (job.Type == AuthEmailJobType.PasswordReset)
        {
            if (user.EmailConfirmed)
            {
                var code = await emailCodes.IssueAsync(
                    user.Id,
                    EmailCodePurpose.ResetPassword,
                    cancellationToken);
                if (code is not null)
                    await authEmails.SendPasswordResetCodeAsync(user.Email, code, cancellationToken);
            }
            return;
        }

        if (user.EmailConfirmed)
        {
            if (job.Type == AuthEmailJobType.RegistrationNotice)
                await authEmails.SendRegistrationAttemptNoticeAsync(user.Email, cancellationToken);
            return;
        }

        var confirmationCode = await emailCodes.IssueAsync(
            user.Id,
            EmailCodePurpose.ConfirmEmail,
            cancellationToken);
        if (confirmationCode is not null)
            await authEmails.SendConfirmationCodeAsync(user.Email, confirmationCode, cancellationToken);
    }

    private sealed record AuthEmailJob(string Email, AuthEmailJobType Type, Guid Id)
    {
        public AuthEmailJob(string email, AuthEmailJobType type) : this(email, type, Guid.NewGuid()) { }
    }

    private enum AuthEmailJobType
    {
        PasswordReset,
        RegistrationNotice,
        Confirmation
    }
}
