using EGX.Vision.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Infrastructure.Email;

public sealed class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _logger.LogInformation(
            "Development email suppressed for subject {Subject}.",
            subject);
        return Task.CompletedTask;
    }
}
