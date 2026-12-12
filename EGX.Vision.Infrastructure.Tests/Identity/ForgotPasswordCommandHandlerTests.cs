using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Application.Features.Identity.Commands.ForgotPassword;

namespace EGX.Vision.Infrastructure.Tests.Identity;

public sealed class ForgotPasswordCommandHandlerTests
{
    [Fact]
    public async Task Handle_EnqueuesEmailWithoutLookingUpAccount()
    {
        var queue = new RecordingPasswordResetEmailQueue();
        var handler = new ForgotPasswordCommandHandler(queue);
        using var cancellation = new CancellationTokenSource();

        await handler.Handle(
            new ForgotPasswordCommand("person@example.com"),
            cancellation.Token);

        Assert.Equal("person@example.com", queue.Email);
        Assert.Equal(cancellation.Token, queue.CancellationToken);
    }

    private sealed class RecordingPasswordResetEmailQueue : IPasswordResetEmailQueue
    {
        public string? Email { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public ValueTask EnqueueAsync(string email, CancellationToken cancellationToken)
        {
            Email = email;
            CancellationToken = cancellationToken;
            return ValueTask.CompletedTask;
        }
    }
}
