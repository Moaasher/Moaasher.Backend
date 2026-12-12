using FluentValidation;

namespace EGX.Vision.Application.Features.MarketData.Commands.ImportDailyPrices;

public sealed class ImportDailyPricesCommandValidator : AbstractValidator<ImportDailyPricesCommand>
{
    public ImportDailyPricesCommandValidator()
    {
        RuleFor(command => command.CompanyId)
            .NotEmpty();

        RuleFor(command => command.SourceFileName)
            .NotEmpty()
            .MaximumLength(255);
    }
}
