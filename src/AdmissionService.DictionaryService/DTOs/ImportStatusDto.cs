namespace AdmissionService.DictionaryService.DTOs;

public class ImportStatusDto
{
    public Guid Id { get; set; }
    public string ImportType { get; set; } = null!;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int TotalRecords { get; set; }
    public int ImportedRecords { get; set; }
    public string Status { get; set; } = null!;
    public string? ErrorMessage { get; set; }
}