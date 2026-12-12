using System.Security.Cryptography;
using System.Text;
using EGX.Vision.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EGX.Vision.Persistence.Identity;

public sealed class EfRefreshTokenStore : IRefreshTokenStore
{
    private readonly AppDbContext _dbContext;

    public EfRefreshTokenStore(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SaveAsync(
        Guid userId,
        Guid familyId,
        string refreshToken,
        DateTimeOffset expiresAt,
        DateTimeOffset sessionExpiresAt,
        CancellationToken cancellationToken)
    {
        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FamilyId = familyId,
            TokenHash = HashToken(refreshToken),
            ExpiresAt = expiresAt,
            SessionExpiresAt = sessionExpiresAt
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<RefreshRotation?> FindAsync(
        string refreshToken,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var tokenHash = HashToken(refreshToken);
        var token = await _dbContext.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(
                refreshToken => refreshToken.TokenHash == tokenHash,
                cancellationToken);
        if (token is null)
        {
            return null;
        }

        if (token.RevokedAt is not null)
        {
            await _dbContext.RefreshTokens
                .Where(refreshToken => refreshToken.FamilyId == token.FamilyId && refreshToken.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        refreshToken => refreshToken.RevokedAt,
                        now),
                    cancellationToken);
            return null;
        }

        return token.ExpiresAt <= now || token.SessionExpiresAt <= now
            ? null
            : new RefreshRotation(
                token.UserId,
                token.FamilyId,
                token.SessionExpiresAt);
    }

    public async Task<bool> RotateAsync(
        string refreshToken,
        string replacementRefreshToken,
        DateTimeOffset replacementExpiresAt,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var tokenHash = HashToken(refreshToken);
        var replacementHash = HashToken(replacementRefreshToken);
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var oldToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(
                refreshToken => refreshToken.TokenHash == tokenHash,
                cancellationToken);
        if (oldToken is not null)
        {
            await LockUserAsync(oldToken.UserId, cancellationToken);
            oldToken = await _dbContext.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
        }
        if (oldToken is null
            || oldToken.ExpiresAt <= now
            || oldToken.SessionExpiresAt <= now)
        {
            return false;
        }

        if (oldToken.RevokedAt is not null)
        {
            await _dbContext.RefreshTokens
                .Where(refreshToken => refreshToken.FamilyId == oldToken.FamilyId && refreshToken.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        refreshToken => refreshToken.RevokedAt,
                        now),
                    cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        var changed = await _dbContext.RefreshTokens
            .Where(refreshToken =>
                refreshToken.Id == oldToken.Id &&
                refreshToken.RevokedAt == null &&
                refreshToken.ExpiresAt > now &&
                refreshToken.SessionExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        refreshToken => refreshToken.RevokedAt,
                        now)
                    .SetProperty(
                        refreshToken => refreshToken.ReplacedByTokenHash,
                        replacementHash),
                cancellationToken);
        if (changed != 1)
        {
            return false;
        }

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = oldToken.UserId,
            FamilyId = oldToken.FamilyId,
            TokenHash = replacementHash,
            ExpiresAt = replacementExpiresAt,
            SessionExpiresAt = oldToken.SessionExpiresAt
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public Task<bool> IsSessionActiveAsync(
        Guid userId,
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        return _dbContext.RefreshTokens.AnyAsync(
            token => token.UserId == userId
                && token.FamilyId == familyId
                && token.RevokedAt == null
                && token.ExpiresAt > now
                && token.SessionExpiresAt > now,
            cancellationToken);
    }

    public async Task RevokeAllForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await LockUserAsync(userId, cancellationToken);
        await _dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return RevokeAllForUserAsync(userId, DateTimeOffset.UtcNow, cancellationToken);
    }

    public async Task RevokeFamilyAsync(
        string refreshToken,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var tokenHash = HashToken(refreshToken);
        var token = await _dbContext.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(
                refreshToken => refreshToken.TokenHash == tokenHash,
                cancellationToken);
        if (token is null)
        {
            return;
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await LockUserAsync(token.UserId, cancellationToken);
        await _dbContext.RefreshTokens
            .Where(refreshToken =>
                refreshToken.FamilyId == token.FamilyId
                && refreshToken.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    refreshToken => refreshToken.RevokedAt,
                    now),
                cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task<int> DeleteExpiredAsync(
        DateTimeOffset expiresBefore,
        CancellationToken cancellationToken)
    {
        return _dbContext.RefreshTokens
            .Where(refreshToken => refreshToken.ExpiresAt <= expiresBefore)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static string HashToken(string refreshToken)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }

    private async Task LockUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({userId.ToString()}, 0))",
            cancellationToken);
    }
}
