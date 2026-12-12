using System.Text;
using EGX.Vision.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace EGX.Vision.Persistence.Identity;

public sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _dbContext;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        SignInManager<ApplicationUser> signInManager,
        AppDbContext dbContext)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
    }

    public async Task<RegisterResult> RegisterAsync(
        string fullName,
        string email,
        string password,
        string phoneNumber,
        CancellationToken cancellationToken)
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
            FullName = fullName.Trim(),
            Email = normalizedEmail,
            UserName = normalizedEmail,
            PhoneNumber = phoneNumber
        };
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var created = await _userManager.CreateAsync(
                user,
                password);
            if (!created.Succeeded)
            {
                await transaction.RollbackAsync(CancellationToken.None);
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
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null || !TryDecode(
            token,
            out var decoded))
        {
            return false;
        }

        return (await _userManager.ConfirmEmailAsync(
            user,
            decoded)).Succeeded;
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

        try
        {
            var result = await _userManager.ResetPasswordAsync(
                user,
                decoded,
                newPassword);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return IdentityOperationResult.Failure(
                    result.Errors.Select(error => error.Description));
            }

            var now = DateTimeOffset.UtcNow;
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
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            return null;
        }

        var result = await _signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);
        return result.Succeeded ? Map(user) : null;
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
                user.EmailConfirmed);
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
