namespace AdmissionService.AdmissionService.Entities;

public class AdmissionApplication
{
    public Guid Id { get; set; }
    public Guid ApplicantUserId { get; set; }
    public AdmissionStatus Status { get; set; } = AdmissionStatus.Created;
    public Guid? AssignedManagerId { get; set; }
    public int? EducationDocumentLevelId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<SelectedProgram> SelectedPrograms { get; set; } = new List<SelectedProgram>();

    public AdmissionApplication()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsEditable => Status != AdmissionStatus.Closed;
}
