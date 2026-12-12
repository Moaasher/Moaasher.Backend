namespace EGX.Vision.Application.Common.Interfaces;

public interface IIdentityService
{
    Task<RegisterResult> RegisterAsync(
        string email,
        CancellationToken cancellationToken);

    Task<IdentityUserData?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IdentityUserData?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken);

    Task<bool> ConfirmEmailAsync(
        Guid id,
        string token,
        string fullName,
        string password,
        string phoneNumber,
        CancellationToken cancellationToken);

    IReadOnlyList<string> LastOperationErrors { get; }

    Task<int> DeleteUnconfirmedUsersAsync(DateTimeOffset createdBefore, CancellationToken cancellationToken);

    Task<string?> GenerateEmailConfirmationTokenAsync(
        string email,
        CancellationToken cancellationToken);

    Task<string?> GeneratePasswordResetTokenAsync(
        string email,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken);

    Task<IdentityUserData?> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetRolesAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<bool> IsAccessTokenCurrentAsync(
        Guid userId,
        string securityStamp,
        CancellationToken cancellationToken);

    Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken);

    Task<bool> UpdateSecurityStampAsync(Guid userId, CancellationToken cancellationToken);

    Task<bool> UpdateRolesAsync(Guid userId, IReadOnlyList<string> roles, CancellationToken cancellationToken);

    Task<bool> SetDisabledAsync(Guid userId, bool disabled, CancellationToken cancellationToken);

    Task<bool> CanDisableAdminAsync(Guid userId, CancellationToken cancellationToken);
}
