
using Application.Common.Interfaces;
using Application.Features.MarketData.DTOs;
using EGX.Vision.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace EGX.Vision.Persistence.Repositories;

public sealed class EfDailyPriceImportRepository : IDailyPriceImportRepository
{
    private readonly AppDbContext _dbContext;

    public EfDailyPriceImportRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> PersistImportAsync(
        Guid companyId,
        IReadOnlyCollection<CsvDailyPriceDto> prices,
        IReadOnlyCollection<PriceImportIssueDto> issues,
        CancellationToken cancellationToken = default)
    {
        var companyExists = await _dbContext.Companies
            .AnyAsync(x => x.Id == companyId, cancellationToken);

        if (!companyExists)
            throw new InvalidOperationException(
                $"Company with ID '{companyId}' was not found.");

        var existingDates = await _dbContext.DailyPrices
            .Where(x => x.CompanyId == companyId)
            .Select(x => x.Date)
            .ToHashSetAsync(cancellationToken);

        var newPrices = prices
            .Where(x => !existingDates.Contains(x.Date))
            .Select(x => new DailyPrice(
                companyId,
                x.Date,
                x.Open,
                x.High,
                x.Low,
                x.Close,
                x.Volume))
            .ToList();

        if (newPrices.Count == 0)
            return 0;

        await _dbContext.DailyPrices.AddRangeAsync(
            newPrices, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return newPrices.Count;
    }
}
