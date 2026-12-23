namespace AdmissionService.DictionaryService.Entities;

public class EducationProgram
{
    public Guid Id { get; set; }
    
    public required string Name { get; set; }
    
    public string? Code { get; set; }
    
    public required string Language { get; set; }
    
    public required string EducationForm { get; set; }
    
    public Guid FacultyId { get; set; }
    
    public int EducationLevelId { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime UpdatedAt { get; set; }
    
    public Faculty? Faculty { get; set; }
    
    public EducationLevel? EducationLevel { get; set; }
    
    public EducationProgram()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateFrom(EducationProgram source)
    {
        Name = source.Name;
        Code = source.Code;
        Language = source.Language;
        EducationForm = source.EducationForm;
        FacultyId = source.FacultyId;
        EducationLevelId = source.EducationLevelId;
        UpdatedAt = DateTime.UtcNow;
    }
}
