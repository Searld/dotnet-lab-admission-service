namespace AdmissionService.Shared.Events;

public record ManagerCreatedEvent(
    Guid ManagerId,
    string Email,
    string FirstName,
    string LastName,
    string Role,
    DateTime CreatedAt);
