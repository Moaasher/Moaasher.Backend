using Application.Features.MarketData.DTOs;

namespace Application.Common.Interfaces;

public interface IPriceImporter
{
    Task<PriceImportResult> ImportAsync(
        Stream csvStream,
        CancellationToken cancellationToken = default);
}