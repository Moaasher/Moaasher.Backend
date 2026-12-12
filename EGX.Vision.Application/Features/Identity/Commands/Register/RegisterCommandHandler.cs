using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using FluentValidation.Results;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Application.Features.Identity.Commands.Register;

public sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand>
{
    private readonly IIdentityService _identityService;
    private readonly IAuthEmailService _authEmailService;
    private readonly ILogger<RegisterCommandHandler> _logger;

    public RegisterCommandHandler(
        IIdentityService identityService,
        IAuthEmailService authEmailService,
        ILogger<RegisterCommandHandler> logger)
    {
        _identityService = identityService;
        _authEmailService = authEmailService;
        _logger = logger;
    }

    public async Task Handle(
        RegisterCommand request,
        CancellationToken cancellationToken)
    {
        var result = await _identityService.RegisterAsync(
            request.FullName,
            request.Email,
            request.Password,
            request.PhoneNumber,
            cancellationToken);
        if (!result.Succeeded)
        {
            throw new ValidationException(
                result.Errors.Select(
                    error => new ValidationFailure(
                        "Registration",
                        error)));
        }

        var token = await _identityService.GenerateEmailConfirmationTokenAsync(
            request.Email,
            cancellationToken);
        if (token is not null)
        {
            try
            {
                await _authEmailService.SendConfirmationAsync(
                    result.UserId,
                    request.Email,
                    request.FullName,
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
                    "Failed to send confirmation email. Failure type: {FailureType}.",
                    exception.GetType().Name);
            }
        }
    }
}
