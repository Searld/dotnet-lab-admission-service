namespace AdmissionService.DictionaryService.DTOs;


public class ProgramDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Code { get; set; }
    public string Language { get; set; } = null!;
    public string EducationForm { get; set; } = null!;
    public FacultyDto? Faculty { get; set; }
    public EducationLevelDto? EducationLevel { get; set; }
    public DateTime CreatedAt { get; set; }
}