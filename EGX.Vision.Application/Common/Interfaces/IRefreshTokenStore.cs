namespace EGX.Vision.Application.Common.Interfaces;

public interface IRefreshTokenStore
{
    Task SaveAsync(
        Guid userId,
        Guid familyId,
        string refreshToken,
        DateTimeOffset expiresAt,
        DateTimeOffset sessionExpiresAt,
        CancellationToken cancellationToken);

    Task<RefreshRotation?> FindAsync(
        string refreshToken,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task<bool> RotateAsync(
        string refreshToken,
        string replacementRefreshToken,
        DateTimeOffset replacementExpiresAt,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task RevokeFamilyAsync(
        string refreshToken,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task<int> DeleteExpiredAsync(
        DateTimeOffset expiresBefore,
        CancellationToken cancellationToken);
}
