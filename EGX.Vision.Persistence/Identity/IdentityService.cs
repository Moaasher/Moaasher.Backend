using System.Text;
using System.Security.Cryptography;
using System.Collections.Concurrent;
using EGX.Vision.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace EGX.Vision.Persistence.Identity;

public sealed class IdentityService : IIdentityService
{
    public IReadOnlyList<string> LastOperationErrors { get; private set; } = [];
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _dbContext;
    private readonly ApplicationUser _dummyUser = new();
    private readonly string _dummyPasswordHash;
    private readonly TimeProvider _timeProvider;
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> LoginLocks = new();

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        SignInManager<ApplicationUser> signInManager,
        AppDbContext dbContext,
        TimeProvider timeProvider)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _dummyPasswordHash = _userManager.PasswordHasher.HashPassword(
            _dummyUser,
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
    }

    public async Task<RegisterResult> RegisterAsync(string email, CancellationToken cancellationToken)
    {
        const string roleName = "Investor";
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            return RegisterResult.Failure(["Investor role does not exist."]);
        }

        var normalizedEmail = email.Trim();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FullName = string.Empty,
            Email = normalizedEmail,
            UserName = normalizedEmail,
            CreatedAt = _timeProvider.GetUtcNow()
        };
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({user.Id.ToString()}, 0))",
            cancellationToken);

        try
        {
            var created = await _userManager.CreateAsync(user);
            if (!created.Succeeded)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                if (created.Errors.Any(error =>
                        error.Code is "DuplicateEmail" or "DuplicateUserName"))
                {
                    return RegisterResult.AlreadyRegistered();
                }

                return RegisterResult.Failure(
                    created.Errors.Select(error => error.Description));
            }

            var assigned = await _userManager.AddToRoleAsync(
                user,
                roleName);
            if (!assigned.Succeeded)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return RegisterResult.Failure(
                    assigned.Errors.Select(error => error.Description));
            }

            await transaction.CommitAsync(cancellationToken);
            return RegisterResult.Success(user.Id);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<IdentityUserData?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Map(await _userManager.FindByIdAsync(id.ToString()));
    }

    public async Task<IdentityUserData?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken)
    {
        return Map(await _userManager.FindByEmailAsync(email.Trim()));
    }

    public async Task<bool> ConfirmEmailAsync(
        Guid id,
        string token,
        string fullName,
        string password,
        string phoneNumber,
        CancellationToken cancellationToken)
    {
        LastOperationErrors = [];
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null || !TryDecode(
            token,
            out var decoded))
        {
            return false;
        }

        if (user.EmailConfirmed || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(password)) return false;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({id.ToString()}, 0))", cancellationToken);
        user.FullName = fullName.Trim();
        user.PhoneNumber = phoneNumber;
        var profileUpdate = await _userManager.UpdateAsync(user);
        if (!profileUpdate.Succeeded)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            return false;
        }
        var confirmed = await _userManager.ConfirmEmailAsync(user, decoded);
        if (!confirmed.Succeeded)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            return false;
        }
        var passwordResult = await _userManager.AddPasswordAsync(user, password);
        if (!passwordResult.Succeeded)
        {
            LastOperationErrors = passwordResult.Errors.Select(error => error.Description).ToArray();
            await transaction.RollbackAsync(CancellationToken.None);
            return false;
        }
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<int> DeleteUnconfirmedUsersAsync(DateTimeOffset createdBefore, CancellationToken cancellationToken)
    {
        return await _userManager.Users
            .Where(user => !user.EmailConfirmed && user.CreatedAt < createdBefore)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<string?> GenerateEmailConfirmationTokenAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        return user is null || user.EmailConfirmed
            ? null
            : await _userManager.GenerateEmailConfirmationTokenAsync(user);
    }

    public async Task<string?> GeneratePasswordResetTokenAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        return user is null || !user.EmailConfirmed
            ? null
            : await _userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<IdentityOperationResult> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user is null || !user.EmailConfirmed || !TryDecode(
            token,
            out var decoded))
        {
            return IdentityOperationResult.Failure(["The reset link is invalid or expired."]);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({user.Id.ToString()}, 0))",
            cancellationToken);

        try
        {
            var result = await _userManager.ResetPasswordAsync(
                user,
                decoded,
                newPassword);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                if (result.Errors.All(error => error.Code.StartsWith(
                        "Password",
                        StringComparison.Ordinal)))
                {
                    return IdentityOperationResult.PasswordPolicyFailure(
                        result.Errors.Select(error => error.Description));
                }

                return IdentityOperationResult.Failure(
                    ["The reset link is invalid or expired."]);
            }

            var now = _timeProvider.GetUtcNow();
            var stampResult = await _userManager.UpdateSecurityStampAsync(user);
            if (!stampResult.Succeeded) throw new InvalidOperationException("Could not update the security stamp after password reset.");
            await _dbContext.RefreshTokens
                .Where(refreshToken =>
                    refreshToken.UserId == user.Id
                    && refreshToken.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        refreshToken => refreshToken.RevokedAt,
                        now),
                    cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return IdentityOperationResult.Success();
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<IdentityUserData?> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        await Task.Delay(250, cancellationToken);
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            _userManager.PasswordHasher.VerifyHashedPassword(
                _dummyUser,
                _dummyPasswordHash,
                password);
            return null;
        }

        var loginLock = LoginLocks.GetOrAdd(user.Id, _ => new SemaphoreSlim(1, 1));
        if (!await loginLock.WaitAsync(0, cancellationToken))
        {
            _userManager.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash ?? _dummyPasswordHash, password);
            return null;
        }
        try
        {
            var result = await _signInManager.CheckPasswordSignInAsync(
                user,
                password,
                lockoutOnFailure: false);
            if (user.EmailConfirmed && !user.IsDisabled && !result.Succeeded && !string.IsNullOrEmpty(user.PasswordHash))
                _userManager.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
            return result.Succeeded && user.EmailConfirmed && !user.IsDisabled ? Map(user) : null;
        }
        finally { loginLock.Release(); }
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user is null
            ? []
            : (await _userManager.GetRolesAsync(user)).ToArray();
    }

    private static IdentityUserData? Map(ApplicationUser? user)
    {
        return user is null
            ? null
            : new IdentityUserData(
                user.Id,
                user.Email ?? string.Empty,
                user.FullName,
                user.EmailConfirmed,
                user.SecurityStamp ?? string.Empty,
                user.IsDisabled);
    }

    public async Task<bool> IsAccessTokenCurrentAsync(
        Guid userId,
        string securityStamp,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user is not null
            && user.EmailConfirmed
            && !string.IsNullOrEmpty(user.SecurityStamp)
            && string.Equals(user.SecurityStamp, securityStamp, StringComparison.Ordinal);
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null || user.IsDisabled) return false;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({userId.ToString()}, 0))", cancellationToken);
        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded) return false;
        var stamp = await _userManager.UpdateSecurityStampAsync(user);
        if (!stamp.Succeeded) throw new InvalidOperationException("Could not update the security stamp after password change.");
        await _dbContext.RefreshTokens.Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, _timeProvider.GetUtcNow()), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateSecurityStampAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null) return false;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({userId.ToString()}, 0))", cancellationToken);
        var result = await _userManager.UpdateSecurityStampAsync(user);
        if (!result.Succeeded) return false;
        await _dbContext.RefreshTokens.Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, _timeProvider.GetUtcNow()), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateRolesAsync(Guid userId, IReadOnlyList<string> roles, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null) return false;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({userId.ToString()}, 0))", cancellationToken);
        var current = await _userManager.GetRolesAsync(user);
        var remove = await _userManager.RemoveFromRolesAsync(user, current);
        if (!remove.Succeeded) return false;
        var add = await _userManager.AddToRolesAsync(user, roles.Distinct(StringComparer.Ordinal).ToArray());
        if (!add.Succeeded) return false;
        var stamp = await _userManager.UpdateSecurityStampAsync(user);
        if (!stamp.Succeeded) throw new InvalidOperationException("Could not update the security stamp after role change.");
        await _dbContext.RefreshTokens.Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, _timeProvider.GetUtcNow()), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetDisabledAsync(Guid userId, bool disabled, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null) return false;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(8675309001)", cancellationToken);
        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({userId.ToString()}, 0))", cancellationToken);
        if (disabled && !await CanDisableAdminCoreAsync(userId))
        {
            await transaction.RollbackAsync(CancellationToken.None);
            return false;
        }
        user.IsDisabled = disabled;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            return false;
        }
        var stamp = await _userManager.UpdateSecurityStampAsync(user);
        if (!stamp.Succeeded) throw new InvalidOperationException("Could not update the security stamp after account status change.");
        if (disabled)
            await _dbContext.RefreshTokens.Where(token => token.UserId == userId && token.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, _timeProvider.GetUtcNow()), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> CanDisableAdminAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(8675309001)", cancellationToken);
        return await CanDisableAdminCoreAsync(userId);
    }

    private async Task<bool> CanDisableAdminCoreAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null) return false;
        if (!await _userManager.IsInRoleAsync(user, "Admin")) return true;
        var admins = await _userManager.GetUsersInRoleAsync("Admin");
        return admins.Any(admin => !admin.IsDisabled && admin.Id != userId);
    }

    private static bool TryDecode(
        string token,
        out string decoded)
    {
        try
        {
            decoded = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            return true;
        }
        catch (FormatException)
        {
            decoded = string.Empty;
            return false;
        }
    }
}
