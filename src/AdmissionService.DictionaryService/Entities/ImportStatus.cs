namespace AdmissionService.DictionaryService.Entities;

public enum ImportState
{
    Pending,
    InProgress,
    Completed,
    Failed
}

public class ImportStatus
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string ImportType { get; private set; }
    public DateTime StartedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; private set; }
    public int TotalRecords { get; private set; }
    public int ImportedRecords { get; private set; }
    public ImportState Status { get; private set; } = ImportState.InProgress;
    public string? ErrorMessage { get; private set; }

    public ImportStatus(string importType) => ImportType = importType;

    public void Complete(int importedCount)
    {
        TotalRecords = importedCount;
        ImportedRecords = importedCount;
        Status = ImportState.Completed;
        CompletedAt = DateTime.UtcNow;
    }

    public void Fail(string message)
    {
        Status = ImportState.Failed;
        ErrorMessage = message;
        CompletedAt = DateTime.UtcNow;
    }
}
