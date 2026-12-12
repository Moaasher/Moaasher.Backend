namespace EGX.Vision.Domain.Market;

public sealed class PriceImportRun
{
    private PriceImportRun()
    {
    }

    public PriceImportRun(
        Guid companyId,
        string sourceFileName,
        DateTimeOffset startedAt,
        Guid? startedByUserId = null)
    {
        Id = Guid.NewGuid();
        CompanyId = companyId;
        SourceFileName = sourceFileName;
        StartedAt = startedAt;
        StartedByUserId = startedByUserId;
        Status = PriceImportStatus.Running;
    }

    public Guid Id
    {
        get; private set;
    }
    public Guid CompanyId
    {
        get; private set;
    }
    public string SourceFileName { get; private set; } = default!;
    public Guid? StartedByUserId { get; private set; }
    public DateTimeOffset StartedAt
    {
        get; private set;
    }
    public DateTimeOffset? CompletedAt
    {
        get; private set;
    }
    public int TotalRows
    {
        get; private set;
    }
    public int InsertedRows
    {
        get; private set;
    }
    public int SkippedRows
    {
        get; private set;
    }
    public int RejectedRows
    {
        get; private set;
    }
    public PriceImportStatus Status
    {
        get; private set;
    }

    public void Complete(
        int totalRows,
        int insertedRows,
        int skippedRows,
        int rejectedRows,
        DateTimeOffset completedAt)
    {
        TotalRows = totalRows;
        InsertedRows = insertedRows;
        SkippedRows = skippedRows;
        RejectedRows = rejectedRows;
        CompletedAt = completedAt;
        Status = PriceImportStatus.Completed;
    }

    public void Fail(DateTimeOffset completedAt)
    {
        CompletedAt = completedAt;
        Status = PriceImportStatus.Failed;
    }
}
