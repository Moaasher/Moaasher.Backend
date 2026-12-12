namespace EGX.Vision.Application.Common.Interfaces;

public interface IRegistrationNoticeQueue
{
    ValueTask EnqueueRegistrationNoticeAsync(string email, CancellationToken cancellationToken);

    ValueTask EnqueueConfirmationAsync(string email, CancellationToken cancellationToken);
}
