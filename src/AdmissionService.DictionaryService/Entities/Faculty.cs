namespace AdmissionService.DictionaryService.Entities;

public class Faculty
{
    public Guid Id { get; set; }
    
    public required string Name { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime UpdatedAt { get; set; }
    
    public ICollection<EducationProgram> Programs { get; set; } = new List<EducationProgram>();
    
    public Faculty()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }
}
