namespace AdmissionService.DictionaryService.Entities;


public class EducationLevel
{
    public int Id { get; set; }
    
    public required string Name { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime UpdatedAt { get; set; }
    
    public EducationLevel()
    {
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }
}
