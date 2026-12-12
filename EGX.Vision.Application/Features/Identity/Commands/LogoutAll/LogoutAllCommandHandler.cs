using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.LogoutAll;

public sealed class LogoutAllCommandHandler(ICurrentUserService currentUser, IIdentityService identity, IRefreshTokenStore tokens) : IRequestHandler<LogoutAllCommand>
{
    public async Task Handle(LogoutAllCommand request, CancellationToken cancellationToken)
    {
        if (!await identity.UpdateSecurityStampAsync(currentUser.UserId, cancellationToken))
            throw new InvalidOperationException("Could not invalidate the current security stamp.");
        await tokens.RevokeAllForUserAsync(currentUser.UserId, cancellationToken);
    }
}
