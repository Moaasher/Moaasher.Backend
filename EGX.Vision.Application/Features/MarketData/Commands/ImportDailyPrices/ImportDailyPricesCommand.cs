using MediatR;

namespace EGX.Vision.Application.Features.MarketData.Commands.ImportDailyPrices;

public sealed record ImportDailyPricesCommand(
    Guid CompanyId,
    Stream CsvStream,
    string SourceFileName = "unknown"
) : IRequest<ImportDailyPricesResult>;
