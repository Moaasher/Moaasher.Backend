using Application.Features.MarketData.DTOs;

namespace Application.Features.MarketData.Commands.ImportDailyPrices;

public sealed record ImportDailyPricesResult(
    Guid ImportRunId,
    int TotalRows,
    int InsertedCount,
    int SkippedCount,
    int RejectedCount,
    IReadOnlyCollection<PriceImportIssueDto> Issues
);
