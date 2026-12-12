using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.Logout;

public sealed class LogoutCommandHandler : IRequestHandler<LogoutCommand>
{
    private readonly IRefreshTokenStore _refreshTokenStore;
    private readonly TimeProvider _timeProvider;

    public LogoutCommandHandler(
        IRefreshTokenStore refreshTokenStore,
        TimeProvider timeProvider)
    {
        _refreshTokenStore = refreshTokenStore;
        _timeProvider = timeProvider;
    }

    public async Task Handle(
        LogoutCommand request,
        CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        await _refreshTokenStore.RevokeFamilyAsync(
            request.RefreshToken,
            now,
            cancellationToken);
    }
}
