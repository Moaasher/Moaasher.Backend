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
            request.FullName,
            request.Password,
            request.PhoneNumber,
            cancellationToken))
        {
            var errors = _identityService.LastOperationErrors;
            if (errors.Count > 0 && errors.All(error => error.StartsWith("Password", StringComparison.OrdinalIgnoreCase)))
                throw new IdentityActionException("The password does not meet the password policy.", errors);
            throw new IdentityActionException(
                "The confirmation link is invalid or expired.",
                ["The confirmation link is invalid or expired."]);
        }
    }
}
