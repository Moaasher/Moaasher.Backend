namespace Application.Features.MarketData.DTOs;

public sealed record PriceImportResult(
    IReadOnlyCollection<CsvDailyPriceDto> Prices,
    IReadOnlyCollection<PriceImportIssueDto> Issues
);