using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Application.Features.MarketData.DTOs;
using EGX.Vision.Domain.Common;
using EGX.Vision.Domain.Market;
using MediatR;

namespace EGX.Vision.Application.Features.MarketData.Commands.ImportDailyPrices;

public sealed class ImportDailyPricesCommandHandler
    : IRequestHandler<ImportDailyPricesCommand, ImportDailyPricesResult>
{
    private readonly IPriceImporter _priceImporter;
    private readonly IDailyPriceImportRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public ImportDailyPricesCommandHandler(
        IPriceImporter priceImporter,
        IDailyPriceImportRepository repository,
        ICurrentUserService currentUser)
    {
        _priceImporter = priceImporter;
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<ImportDailyPricesResult> Handle(
        ImportDailyPricesCommand request,
        CancellationToken cancellationToken)
    {
        var importRunId = await _repository.StartImportAsync(
            request.CompanyId,
            request.SourceFileName,
            _currentUser.UserIdOrNull,
            cancellationToken);

        try
        {
            var importResult = await _priceImporter.ImportAsync(
                request.CsvStream,
                cancellationToken);

            var dailyPrices = new List<DailyPrice>();
            var issues = importResult.Issues.ToList();

            foreach (var price in importResult.Prices)
            {
                try
                {
                    var dailyPrice = new DailyPrice(
                        request.CompanyId,
                        price.Date,
                        price.Open,
                        price.High,
                        price.Low,
                        price.Close,
                        price.Volume);

                    dailyPrices.Add(dailyPrice);
                }
                catch (DomainException ex)
                {
                    issues.Add(new PriceImportIssueDto(
                        price.RowNumber,
                        price.RawData,
                        ex.Message));
                }
            }

            var (insertedCount, skippedCount) =
                await _repository.CompleteImportAsync(
                    importRunId,
                    request.CompanyId,
                    dailyPrices,
                    issues,
                    cancellationToken);

            var totalRows = dailyPrices.Count + issues.Count;

            return new ImportDailyPricesResult(
                importRunId,
                totalRows,
                insertedCount,
                skippedCount,
                issues.Count,
                issues);
        }
        catch
        {
            await _repository.FailImportAsync(
                importRunId,
                CancellationToken.None);

            throw;
        }
    }
}
