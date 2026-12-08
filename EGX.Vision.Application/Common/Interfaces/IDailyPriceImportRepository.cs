using Application.Features.MarketData.DTOs;

namespace Application.Common.Interfaces;

public interface IDailyPriceImportRepository
{
    Task<Guid> StartImportAsync(Guid companyId, string sourceFileName, CancellationToken cancellationToken = default);

    Task<(int InsertedCount, int SkippedCount)> CompleteImportAsync(
        Guid importRunId,
        Guid companyId,
        IReadOnlyCollection<CsvDailyPriceDto> prices,
        IReadOnlyCollection<PriceImportIssueDto> issues,
        CancellationToken cancellationToken = default);

    Task FailImportAsync(Guid importRunId, CancellationToken cancellationToken = default);
}
