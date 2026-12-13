namespace AdmissionService.DictionaryService.DTOs;

public class FacultyDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}