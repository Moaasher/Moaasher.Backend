using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ForgotPassword;

public sealed class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand>
{
    private readonly IPasswordResetEmailQueue _passwordResetEmailQueue;

    public ForgotPasswordCommandHandler(
        IPasswordResetEmailQueue passwordResetEmailQueue)
    {
        _passwordResetEmailQueue = passwordResetEmailQueue;
    }

    public async Task Handle(
        ForgotPasswordCommand request,
        CancellationToken cancellationToken)
    {
        await _passwordResetEmailQueue.EnqueueAsync(request.Email, cancellationToken);
    }
}
