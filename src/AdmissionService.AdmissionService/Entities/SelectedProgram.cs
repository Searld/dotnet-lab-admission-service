namespace AdmissionService.AdmissionService.Entities;

public class SelectedProgram
{
    public Guid Id { get; set; }
    public Guid AdmissionApplicationId { get; set; }
    public Guid ProgramId { get; set; }
    public int EducationLevelId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public string? ProgramCode { get; set; }
    public Guid FacultyId { get; set; }
    public string FacultyName { get; set; } = string.Empty;
    public string EducationLevelName { get; set; } = string.Empty;
    public int Priority { get; set; }
    public DateTime CreatedAt { get; set; }

    public AdmissionApplication? AdmissionApplication { get; set; }

    public SelectedProgram()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
    }
}
