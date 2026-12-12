using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ConfirmEmail;

public sealed class ConfirmEmailCommandHandler : IRequestHandler<ConfirmEmailCommand>
{
    private readonly IIdentityService _identityService;

    public ConfirmEmailCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task Handle(
        ConfirmEmailCommand request,
        CancellationToken cancellationToken)
    {
        if (!await _identityService.ConfirmEmailAsync(
            request.UserId,
            request.Token,
            cancellationToken))
        {
            throw new IdentityActionException(
                "The confirmation link is invalid or expired.",
                ["The confirmation link is invalid or expired."]);
        }
    }
}
