using EGX.Vision.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Application.Features.Identity.Commands.ResendConfirmation;

public sealed class ResendConfirmationCommandHandler : IRequestHandler<ResendConfirmationCommand>
{
    private readonly IIdentityService _identityService;
    private readonly IAuthEmailService _authEmailService;
    private readonly ILogger<ResendConfirmationCommandHandler> _logger;

    public ResendConfirmationCommandHandler(
        IIdentityService identityService,
        IAuthEmailService authEmailService,
        ILogger<ResendConfirmationCommandHandler> logger)
    {
        _identityService = identityService;
        _authEmailService = authEmailService;
        _logger = logger;
    }

    public async Task Handle(
        ResendConfirmationCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _identityService.FindByEmailAsync(
            request.Email,
            cancellationToken);
        if (user is null || user.EmailConfirmed)
        {
            return;
        }

        var token = await _identityService.GenerateEmailConfirmationTokenAsync(
            request.Email,
            cancellationToken);
        if (token is null)
        {
            return;
        }

        try
        {
            await _authEmailService.SendConfirmationAsync(
                user.Id,
                user.Email,
                user.FullName,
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
                "Failed to resend confirmation email. Failure type: {FailureType}.",
                exception.GetType().Name);
        }
    }
}
