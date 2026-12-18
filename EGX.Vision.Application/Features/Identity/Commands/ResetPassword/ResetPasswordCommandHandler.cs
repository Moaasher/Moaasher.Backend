using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ResetPassword;

public sealed class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand>
{
    private const string InvalidCodeMessage = "The code is invalid or expired.";
    private readonly IIdentityService _identityService;
    private readonly IEmailCodeService _emailCodeService;

    public ResetPasswordCommandHandler(
        IIdentityService identityService,
        IEmailCodeService emailCodeService)
    {
        _identityService = identityService;
        _emailCodeService = emailCodeService;
    }

    public async Task Handle(
        ResetPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _identityService.FindByEmailAsync(request.Email, cancellationToken);
        if (user is null || !user.EmailConfirmed)
            throw InvalidCode();

        var verification = await _emailCodeService.VerifyAsync(
            user.Id,
            EmailCodePurpose.ResetPassword,
            request.Code,
            cancellationToken);
        if (verification is null)
            throw InvalidCode();

        var token = await _identityService.GeneratePasswordResetTokenAsync(
            request.Email,
            cancellationToken);
        if (token is null)
            throw InvalidCode();

        var result = await _identityService.ResetPasswordAsync(
            request.Email,
            token,
            request.NewPassword,
            cancellationToken);
        if (!result.Succeeded)
        {
            if (result.IsPasswordPolicyFailure)
                throw new IdentityActionException(
                    "The new password does not meet the password policy.",
                    result.Errors);
            throw InvalidCode();
        }

        await _emailCodeService.DeleteAsync(verification, cancellationToken);
    }

    private static IdentityActionException InvalidCode() =>
        new(InvalidCodeMessage, [InvalidCodeMessage]);
}
