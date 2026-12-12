namespace EGX.Vision.Application.Common.Interfaces;

public interface IIdentityService
{
    Task<RegisterResult> RegisterAsync(
        string fullName,
        string email,
        string password,
        string phoneNumber,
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
        CancellationToken cancellationToken);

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
}
