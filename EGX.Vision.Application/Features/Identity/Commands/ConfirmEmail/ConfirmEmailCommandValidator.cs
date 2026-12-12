using FluentValidation;

namespace EGX.Vision.Application.Features.Identity.Commands.ConfirmEmail;

public sealed class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().Length(2, 200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(10);
        RuleFor(x => x.ConfirmPassword).Equal(x => x.Password);
        RuleFor(x => x.PhoneNumber).NotEmpty().Matches(@"^\+?[0-9 ()-]{7,32}$");
    }
}
