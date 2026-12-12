using EGX.Vision.Application.Features.MarketData.DTOs;
using EGX.Vision.Domain.Market;

namespace EGX.Vision.Application.Common.Interfaces;

public interface IDailyPriceImportRepository
{
    Task<Guid> StartImportAsync(
        Guid companyId,
        string sourceFileName,
        Guid? startedByUserId,
        CancellationToken cancellationToken = default);

    Task<(int InsertedCount, int SkippedCount)> CompleteImportAsync(
        Guid importRunId,
        Guid companyId,
        IReadOnlyCollection<DailyPrice> prices,
        IReadOnlyCollection<PriceImportIssueDto> issues,
        CancellationToken cancellationToken = default);

    Task FailImportAsync(
        Guid importRunId,
        CancellationToken cancellationToken = default);
}
