using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ChangePassword;

public sealed class ChangePasswordCommandHandler(
    IIdentityService identity,
    ICurrentUserService currentUser)
    : IRequestHandler<ChangePasswordCommand>
{
    public async Task Handle(
        ChangePasswordCommand request,
        CancellationToken cancellationToken)
    {
        var changed = await identity.ChangePasswordAsync(
            currentUser.UserId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        if (!changed)
            throw new IdentityActionException(
                "Password could not be changed.", ["Current password is incorrect or the account is unavailable."]);
    }
}
