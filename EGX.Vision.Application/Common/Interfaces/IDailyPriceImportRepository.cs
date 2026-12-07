using Application.Features.MarketData.DTOs;

namespace Application.Common.Interfaces;

public interface IDailyPriceImportRepository
{
    Task<int> PersistImportAsync(
        Guid companyId,
        IReadOnlyCollection<CsvDailyPriceDto> prices,
        IReadOnlyCollection<PriceImportIssueDto> issues,
        CancellationToken cancellationToken = default);
}