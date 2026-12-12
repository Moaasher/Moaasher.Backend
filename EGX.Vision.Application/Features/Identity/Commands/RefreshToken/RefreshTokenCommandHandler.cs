using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Application.Common.Exceptions;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.RefreshToken;

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, TokenPair>
{
    private readonly IRefreshTokenStore _refreshTokenStore;
    private readonly IIdentityService _identityService;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _timeProvider;

    public RefreshTokenCommandHandler(
        IRefreshTokenStore refreshTokenStore,
        IIdentityService identityService,
        ITokenService tokenService,
        TimeProvider timeProvider)
    {
        _refreshTokenStore = refreshTokenStore;
        _identityService = identityService;
        _tokenService = tokenService;
        _timeProvider = timeProvider;
    }

    public async Task<TokenPair> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var rotated = await _refreshTokenStore.FindAsync(
            request.RefreshToken,
            now,
            cancellationToken);
        if (rotated is null)
        {
            throw InvalidToken();
        }

        var user = await _identityService.FindByIdAsync(
            rotated.UserId,
            cancellationToken);
        if (user is null || !user.EmailConfirmed)
        {
            throw InvalidToken();
        }

        var pair = _tokenService.Create(
            user,
            await _identityService.GetRolesAsync(
                user.Id,
                cancellationToken),
            _tokenService.CreateRefreshToken(),
            now,
            rotated.SessionExpiresAt);
        if (!await _refreshTokenStore.RotateAsync(
            request.RefreshToken,
            pair.RefreshToken,
            pair.RefreshTokenExpiresAt,
            now,
            cancellationToken))
        {
            throw InvalidToken();
        }

        return pair;
    }

    private static AuthenticationFailedException InvalidToken()
    {
        return new AuthenticationFailedException(
            "The refresh token is invalid or expired.");
    }
}
