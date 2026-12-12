using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using FluentValidation.Results;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.Register;

public sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand>
{
    private readonly IIdentityService _identityService;
    private readonly IRegistrationNoticeQueue _registrationNoticeQueue;

    public RegisterCommandHandler(
        IIdentityService identityService,
        IRegistrationNoticeQueue registrationNoticeQueue)
    {
        _identityService = identityService;
        _registrationNoticeQueue = registrationNoticeQueue;
    }

    public async Task Handle(
        RegisterCommand request,
        CancellationToken cancellationToken)
    {
        var result = await _identityService.RegisterAsync(
            request.Email,
            cancellationToken);
        if (!result.Succeeded)
        {
            if (result.DuplicateEmail)
            {
                await _registrationNoticeQueue.EnqueueRegistrationNoticeAsync(
                    request.Email,
                    cancellationToken);
                return;
            }

            throw new ValidationException(
                result.Errors.Select(error => new ValidationFailure(
                    "Registration",
                    error)));
        }

        await _registrationNoticeQueue.EnqueueConfirmationAsync(request.Email, cancellationToken);
    }
}
