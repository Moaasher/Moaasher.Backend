namespace EGX.Vision.Application.Features.MarketData.DTOs;

public sealed record PriceImportIssueDto(
    int RowNumber,
    string RawData,
    string Reason
);
