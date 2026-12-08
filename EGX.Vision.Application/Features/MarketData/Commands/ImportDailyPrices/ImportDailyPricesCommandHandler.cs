using Application.Common.Interfaces;
using MediatR;

namespace Application.Features.MarketData.Commands.ImportDailyPrices;

public sealed class ImportDailyPricesCommandHandler
    : IRequestHandler<ImportDailyPricesCommand, ImportDailyPricesResult>
{
    private readonly IPriceImporter _priceImporter;
    private readonly IDailyPriceImportRepository _repository;

    public ImportDailyPricesCommandHandler(
        IPriceImporter priceImporter,
        IDailyPriceImportRepository repository)
    {
        _priceImporter = priceImporter;
        _repository = repository;
    }

    public async Task<ImportDailyPricesResult> Handle(
        ImportDailyPricesCommand request,
        CancellationToken cancellationToken)
    {
        var importRunId = await _repository.StartImportAsync(
            request.CompanyId, request.SourceFileName, cancellationToken);

        try
        {
            var importResult = await _priceImporter.ImportAsync(request.CsvStream, cancellationToken);
            var (insertedCount, skippedCount) = await _repository.CompleteImportAsync(
                importRunId, request.CompanyId, importResult.Prices, importResult.Issues, cancellationToken);

            var totalRows = importResult.Prices.Count + importResult.Issues.Count;

            return new ImportDailyPricesResult(importRunId, totalRows, insertedCount, skippedCount,
                importResult.Issues.Count, importResult.Issues);
        }
        catch
        {
            await _repository.FailImportAsync(importRunId, cancellationToken);
            throw;
        }
    }
}
