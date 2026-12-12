namespace EGX.Vision.Application.Common.Interfaces;

public interface IAuthEmailService
{
    Task SendConfirmationAsync(
        Guid userId,
        string email,
        string token,
        CancellationToken cancellationToken);

    Task SendPasswordResetAsync(
        string email,
        string token,
        CancellationToken cancellationToken);

    Task SendRegistrationAttemptNoticeAsync(
        string email,
        CancellationToken cancellationToken);
}
