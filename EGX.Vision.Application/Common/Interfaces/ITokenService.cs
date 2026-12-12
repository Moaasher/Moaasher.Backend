namespace EGX.Vision.Application.Common.Interfaces;

public interface ITokenService
{
    string CreateRefreshToken();

    TokenPair Create(
        IdentityUserData user,
        IEnumerable<string> roles,
        string refreshToken,
        DateTimeOffset now,
        DateTimeOffset? sessionExpiresAt,
        Guid sessionId);
}
