using System.Globalization;
using System.Security.Cryptography;
using EGX.Vision.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EGX.Vision.Persistence.Identity;

public sealed class EmailCodeService : IEmailCodeService
{
    public const int MaximumAttempts = 5;
    public const int MaximumSendsPerHour = 5;
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan SendWindow = TimeSpan.FromHours(1);

    private readonly AppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly PasswordHasher<EmailCode> _passwordHasher = new();

    public EmailCodeService(AppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<string?> IssueAsync(
        Guid userId,
        EmailCodePurpose purpose,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var lockKey = $"{userId:N}:{purpose}";
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
            cancellationToken);

        var now = _timeProvider.GetUtcNow();
        var emailCode = await _dbContext.EmailCodes.SingleOrDefaultAsync(
            entry => entry.UserId == userId && entry.Purpose == purpose,
            cancellationToken);
        var recentSends = emailCode?.RecentSendTimes
            .Where(sentAt => sentAt > now - SendWindow)
            .Order()
            .ToArray() ?? [];
        if (recentSends.Length >= MaximumSendsPerHour)
        {
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        if (emailCode is null)
        {
            emailCode = new EmailCode
            {
                UserId = userId,
                Purpose = purpose,
                RecentSendTimes = [.. recentSends, now]
            };
            _dbContext.EmailCodes.Add(emailCode);
        }
        else
        {
            emailCode.RecentSendTimes = [.. recentSends, now];
        }

        emailCode.CodeHash = _passwordHasher.HashPassword(emailCode, code);
        emailCode.ExpiresAt = now + CodeLifetime;
        emailCode.Attempts = 0;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return code;
    }

    public async Task<EmailCodeVerification?> VerifyAsync(
        Guid userId,
        EmailCodePurpose purpose,
        string code,
        CancellationToken cancellationToken)
    {
        if (code.Length != 6 || code.Any(character => character is < '0' or > '9'))
            return null;

        var now = _timeProvider.GetUtcNow();
        var storedCode = await _dbContext.EmailCodes
            .AsNoTracking()
            .Where(entry => entry.UserId == userId && entry.Purpose == purpose)
            .Select(entry => new { entry.CodeHash, entry.ExpiresAt, entry.Attempts })
            .SingleOrDefaultAsync(cancellationToken);
        if (storedCode is null
            || storedCode.ExpiresAt <= now
            || storedCode.Attempts >= MaximumAttempts)
        {
            return null;
        }

        var hasherUser = new EmailCode { UserId = userId, Purpose = purpose };
        if (_passwordHasher.VerifyHashedPassword(hasherUser, storedCode.CodeHash, code)
            != PasswordVerificationResult.Failed)
        {
            return new EmailCodeVerification(userId, purpose, storedCode.CodeHash);
        }

        await _dbContext.EmailCodes
            .Where(entry =>
                entry.UserId == userId
                && entry.Purpose == purpose
                && entry.CodeHash == storedCode.CodeHash
                && entry.ExpiresAt > now
                && entry.Attempts < MaximumAttempts)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(entry => entry.Attempts, entry => entry.Attempts + 1),
                cancellationToken);

        return null;
    }

    public async Task DeleteAsync(
        EmailCodeVerification verification,
        CancellationToken cancellationToken)
    {
        await _dbContext.EmailCodes
            .Where(entry =>
                entry.UserId == verification.UserId
                && entry.Purpose == verification.Purpose
                && entry.CodeHash == verification.CodeHash)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
