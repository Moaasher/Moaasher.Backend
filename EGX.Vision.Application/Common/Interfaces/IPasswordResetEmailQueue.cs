namespace EGX.Vision.Application.Common.Interfaces;

public interface IPasswordResetEmailQueue
{
    ValueTask EnqueueAsync(string email, CancellationToken cancellationToken);
}
