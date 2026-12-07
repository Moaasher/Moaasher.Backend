namespace Application.Features.MarketData.DTOs;

public sealed record CsvDailyPriceDto(
    DateOnly Date,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    decimal? Volume
);