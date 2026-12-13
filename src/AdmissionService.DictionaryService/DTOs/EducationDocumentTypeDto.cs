namespace AdmissionService.DictionaryService.DTOs;

public class EducationDocumentTypeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public EducationLevelDto? EducationLevel { get; set; }
    public List<EducationLevelDto>? NextEducationLevels { get; set; }
    public DateTime CreatedAt { get; set; }
}