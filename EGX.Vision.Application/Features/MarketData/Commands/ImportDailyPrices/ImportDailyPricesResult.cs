using EGX.Vision.Application.Features.MarketData.DTOs;

namespace EGX.Vision.Application.Features.MarketData.Commands.ImportDailyPrices;

public sealed record ImportDailyPricesResult(
    Guid ImportRunId,
    int TotalRows,
    int InsertedCount,
    int SkippedCount,
    int RejectedCount,
    IReadOnlyCollection<PriceImportIssueDto> Issues
);
