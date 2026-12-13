namespace AdmissionService.Shared.Events;

public record ManagerAssignedToAdmissionEvent(
    Guid AdmissionId,
    Guid ApplicantUserId,
    Guid ManagerId,
    string? ManagerEmail,
    DateTime AssignedAt);
