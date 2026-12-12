using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.SetUserDisabled;

public sealed class SetUserDisabledCommandHandler(ICurrentUserService currentUser, IIdentityService identity) : IRequestHandler<SetUserDisabledCommand>
{
    public async Task Handle(SetUserDisabledCommand request, CancellationToken cancellationToken)
    {
        if (request.Disabled && request.UserId == currentUser.UserId)
            throw new IdentityActionException("Account status cannot be changed.", ["An administrator cannot disable their own account."]);
        if (request.Disabled && !await identity.CanDisableAdminAsync(request.UserId, cancellationToken))
            throw new IdentityActionException("Account status cannot be changed.", ["The last active administrator cannot be disabled."]);
        if (!await identity.SetDisabledAsync(request.UserId, request.Disabled, cancellationToken))
            throw new IdentityActionException("Account status cannot be changed.", ["The account was not found or could not be updated."]);
    }
}
