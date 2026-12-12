using FluentValidation;

namespace EGX.Vision.Application.Features.Identity.Commands.ResetPassword;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).MinimumLength(10);
        RuleFor(x => x.ConfirmPassword).Equal(x => x.NewPassword);
    }
}
