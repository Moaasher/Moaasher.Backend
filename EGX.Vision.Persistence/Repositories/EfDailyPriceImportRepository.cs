
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Features.MarketData.DTOs;
using EGX.Vision.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Persistence.Repositories;

public sealed class EfDailyPriceImportRepository : IDailyPriceImportRepository
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<EfDailyPriceImportRepository> _logger;

    public EfDailyPriceImportRepository(AppDbContext dbContext, ILogger<EfDailyPriceImportRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Guid> StartImportAsync(
        Guid companyId,
        string sourceFileName,
        Guid? startedByUserId,
        CancellationToken cancellationToken = default)
    {
        var companyExists = await _dbContext.Companies.AnyAsync(
            company => company.Id == companyId,
            cancellationToken);
        if (!companyExists)
        {
            throw new NotFoundException($"Company with ID '{companyId}' was not found.");
        }

        var run = new PriceImportRun(
            companyId,
            sourceFileName,
            DateTimeOffset.UtcNow,
            startedByUserId);
        _dbContext.PriceImportRuns.Add(run);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Daily price import started. ImportRunId: {ImportRunId}; ActorUserId: {ActorUserId}.", run.Id, startedByUserId);
        return run.Id;
    }

    public async Task<(int InsertedCount, int SkippedCount)> CompleteImportAsync(
        Guid importRunId,
        Guid companyId,
        IReadOnlyCollection<DailyPrice> prices,
        IReadOnlyCollection<PriceImportIssueDto> issues,
        CancellationToken cancellationToken = default)
    {
        var run = await _dbContext.PriceImportRuns.SingleAsync(
            importRun => importRun.Id == importRunId,
            cancellationToken);
        var existingDates = await _dbContext.DailyPrices
            .Where(x => x.CompanyId == companyId)
            .Select(x => x.Date)
            .ToHashSetAsync(cancellationToken);

        var newPrices = prices
            .Where(x => !existingDates.Contains(x.Date))
            .ToList();

        var insertedCount = newPrices.Count;
        var skippedCount = prices.Count - insertedCount;
        await _dbContext.DailyPrices.AddRangeAsync(
            newPrices,
            cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var totalRows = prices.Count + issues.Count;
        run.Complete(
            totalRows,
            insertedCount,
            skippedCount,
            issues.Count,
            now);
        _dbContext.PriceImportIssues.AddRange(issues.Select(issue => new PriceImportIssue(
            importRunId,
            issue.RowNumber,
            issue.RawData,
            issue.Reason,
            now)));

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Daily price import completed. ImportRunId: {ImportRunId}; InsertedRows: {InsertedRows}; RejectedRows: {RejectedRows}.", importRunId, insertedCount, issues.Count);

        return (insertedCount, skippedCount);
    }

    public async Task FailImportAsync(
        Guid importRunId,
        CancellationToken cancellationToken = default)
    {
        _dbContext.ChangeTracker.Clear();

        var run = await _dbContext.PriceImportRuns.SingleOrDefaultAsync(
            importRun => importRun.Id == importRunId,
            cancellationToken);
        if (run is null)
        {
            return;
        }

        run.Fail(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogWarning("Daily price import failed. ImportRunId: {ImportRunId}.", importRunId);
    }
}
