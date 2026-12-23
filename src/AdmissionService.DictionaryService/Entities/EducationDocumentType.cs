namespace AdmissionService.DictionaryService.Entities;

public class EducationDocumentType
{
    public Guid Id { get; set; }
    
    public required string Name { get; set; }
    
    public int EducationLevelId { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime UpdatedAt { get; set; }
    
    public EducationLevel? EducationLevel { get; set; }
    
    public ICollection<EducationLevel> NextEducationLevels { get; set; } = new List<EducationLevel>();
    
    public EducationDocumentType()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void BeginUpdate(string name, int educationLevelId)
    {
        Name = name;
        EducationLevelId = educationLevelId;
        UpdatedAt = DateTime.UtcNow;
        NextEducationLevels.Clear();
    }
}
