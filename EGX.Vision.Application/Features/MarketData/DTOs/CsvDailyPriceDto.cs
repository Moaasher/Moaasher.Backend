namespace EGX.Vision.Application.Features.MarketData.DTOs;

public sealed record CsvDailyPriceDto(
    DateOnly Date,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    long? Volume,
    int RowNumber,
    string RawData
);
