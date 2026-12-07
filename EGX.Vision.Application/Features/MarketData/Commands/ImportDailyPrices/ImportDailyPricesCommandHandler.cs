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
        var importResult = await _priceImporter.ImportAsync(
            request.CsvStream,
            cancellationToken);

        var insertedCount = await _repository.PersistImportAsync(
            request.CompanyId,
            importResult.Prices,
            importResult.Issues,
            cancellationToken);

        var totalRows =
            importResult.Prices.Count + importResult.Issues.Count;

        var skippedCount =
            importResult.Prices.Count - insertedCount;

        return new ImportDailyPricesResult(
            TotalRows: totalRows,
            InsertedCount: insertedCount,
            SkippedCount: skippedCount,
            RejectedCount: importResult.Issues.Count,
            Issues: importResult.Issues
        );
    }
}