namespace AdmissionService.UserService.Clients;

public class AdmissionAccessDto
{
    public bool IsEditable { get; set; }
    public Guid? AssignedManagerId { get; set; }
    public Guid ApplicantUserId { get; set; }
}