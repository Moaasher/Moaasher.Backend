namespace EGX.Vision.Application.Common.Interfaces;

public interface IAuthEmailService
{
    Task SendConfirmationCodeAsync(
        string email,
        string code,
        CancellationToken cancellationToken);

    Task SendPasswordResetCodeAsync(
        string email,
        string code,
        CancellationToken cancellationToken);

    Task SendRegistrationAttemptNoticeAsync(
        string email,
        CancellationToken cancellationToken);
}
