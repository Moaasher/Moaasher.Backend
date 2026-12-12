using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Application.Common.Exceptions;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.Login;

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, TokenPair>
{
    private readonly IIdentityService _identityService;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenStore _refreshTokenStore;
    private readonly TimeProvider _timeProvider;

    public LoginCommandHandler(
        IIdentityService identityService,
        ITokenService tokenService,
        IRefreshTokenStore refreshTokenStore,
        TimeProvider timeProvider)
    {
        _identityService = identityService;
        _tokenService = tokenService;
        _refreshTokenStore = refreshTokenStore;
        _timeProvider = timeProvider;
    }

    public async Task<TokenPair> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _identityService.ValidateCredentialsAsync(
            request.Email,
            request.Password,
            cancellationToken);
        if (user is null)
        {
            throw new AuthenticationFailedException(
                "Invalid email or password, or the account is not confirmed.");
        }

        var now = _timeProvider.GetUtcNow();
        var family = Guid.NewGuid();
        var pair = _tokenService.Create(
            user,
            await _identityService.GetRolesAsync(
                user.Id,
                cancellationToken),
            _tokenService.CreateRefreshToken(),
            now,
            null,
            family);
        await _refreshTokenStore.SaveAsync(
            user.Id,
            family,
            pair.RefreshToken,
            pair.RefreshTokenExpiresAt,
            pair.SessionExpiresAt,
            cancellationToken);
        return pair;
    }
}
