namespace EGX.Vision.Domain.Market;

public sealed class PriceImportIssue
{
    private PriceImportIssue()
    {
    }

    public PriceImportIssue(
        Guid importRunId,
        int rowNumber,
        string rawData,
        string reason,
        DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        ImportRunId = importRunId;
        RowNumber = rowNumber;
        RawData = rawData;
        Reason = reason;
        CreatedAt = createdAt;
    }

    public Guid Id
    {
        get; private set;
    }
    public Guid ImportRunId
    {
        get; private set;
    }
    public int RowNumber
    {
        get; private set;
    }
    public string RawData { get; private set; } = default!;
    public string Reason { get; private set; } = default!;
    public DateTimeOffset CreatedAt
    {
        get; private set;
    }
}
