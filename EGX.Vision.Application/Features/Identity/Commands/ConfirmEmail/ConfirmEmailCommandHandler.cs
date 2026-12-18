using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ConfirmEmail;

public sealed class ConfirmEmailCommandHandler : IRequestHandler<ConfirmEmailCommand>
{
    private const string InvalidCodeMessage = "The code is invalid or expired.";
    private readonly IIdentityService _identityService;
    private readonly IEmailCodeService _emailCodeService;

    public ConfirmEmailCommandHandler(
        IIdentityService identityService,
        IEmailCodeService emailCodeService)
    {
        _identityService = identityService;
        _emailCodeService = emailCodeService;
    }

    public async Task Handle(
        ConfirmEmailCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _identityService.FindByEmailAsync(request.Email, cancellationToken);
        if (user is null || user.EmailConfirmed)
            throw InvalidCode();

        var verification = await _emailCodeService.VerifyAsync(
            user.Id,
            EmailCodePurpose.ConfirmEmail,
            request.Code,
            cancellationToken);
        if (verification is null)
            throw InvalidCode();

        var token = await _identityService.GenerateEmailConfirmationTokenAsync(
            request.Email,
            cancellationToken);
        if (token is null)
            throw InvalidCode();

        if (!await _identityService.ConfirmEmailAsync(
            user.Id,
            token,
            request.FullName,
            request.Password,
            request.PhoneNumber,
            cancellationToken))
        {
            var errors = _identityService.LastOperationErrors;
            if (errors.Count > 0 && errors.All(error => error.StartsWith("Password", StringComparison.OrdinalIgnoreCase)))
                throw new IdentityActionException("The password does not meet the password policy.", errors);
            throw InvalidCode();
        }

        await _emailCodeService.DeleteAsync(verification, cancellationToken);
    }

    private static IdentityActionException InvalidCode() =>
        new(InvalidCodeMessage, [InvalidCodeMessage]);
}
