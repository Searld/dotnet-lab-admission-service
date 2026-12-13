namespace AdmissionService.Shared.Events;

public record AdmissionStatusChangedEvent(
    Guid AdmissionId,
    Guid ApplicantUserId,
    string OldStatus,
    string NewStatus,
    DateTime ChangedAt);
