using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ResendConfirmation;

public sealed class ResendConfirmationCommandHandler : IRequestHandler<ResendConfirmationCommand>
{
    private readonly IRegistrationNoticeQueue _registrationNoticeQueue;

    public ResendConfirmationCommandHandler(IRegistrationNoticeQueue registrationNoticeQueue)
    {
        _registrationNoticeQueue = registrationNoticeQueue;
    }

    public async Task Handle(
        ResendConfirmationCommand request,
        CancellationToken cancellationToken)
    {
        await _registrationNoticeQueue.EnqueueConfirmationAsync(request.Email, cancellationToken);
    }
}
