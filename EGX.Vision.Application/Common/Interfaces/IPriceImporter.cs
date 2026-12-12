using EGX.Vision.Application.Features.MarketData.DTOs;

namespace EGX.Vision.Application.Common.Interfaces;

public interface IPriceImporter
{
    Task<PriceImportResult> ImportAsync(
        Stream csvStream,
        CancellationToken cancellationToken = default);
}
