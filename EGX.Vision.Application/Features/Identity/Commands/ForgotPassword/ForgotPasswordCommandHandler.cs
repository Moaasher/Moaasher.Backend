using EGX.Vision.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Application.Features.Identity.Commands.ForgotPassword;

public sealed class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand>
{
    private readonly IIdentityService _identityService;
    private readonly IAuthEmailService _authEmailService;
    private readonly ILogger<ForgotPasswordCommandHandler> _logger;

    public ForgotPasswordCommandHandler(
        IIdentityService identityService,
        IAuthEmailService authEmailService,
        ILogger<ForgotPasswordCommandHandler> logger)
    {
        _identityService = identityService;
        _authEmailService = authEmailService;
        _logger = logger;
    }

    public async Task Handle(
        ForgotPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var token = await _identityService.GeneratePasswordResetTokenAsync(
            request.Email,
            cancellationToken);
        if (token is null)
        {
            return;
        }

        try
        {
            await _authEmailService.SendPasswordResetAsync(
                request.Email,
                token,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "Failed to send password reset email. Failure type: {FailureType}.",
                exception.GetType().Name);
        }
    }
}
