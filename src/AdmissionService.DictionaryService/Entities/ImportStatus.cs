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
    public Guid Id { get; set; }
    
    public required string ImportType { get; set; }
    
    public DateTime StartedAt { get; set; }
    
    public DateTime? CompletedAt { get; set; }
    
    public int TotalRecords { get; set; }
    
    public int ImportedRecords { get; set; }
    
    public ImportState Status { get; set; } = ImportState.Pending;
    
    public string? ErrorMessage { get; set; }
    
    public ImportStatus()
    {
        Id = Guid.NewGuid();
        StartedAt = DateTime.UtcNow;
    }
}
