namespace AdmissionService.Shared.Events;

public static class EventRoutingKeys
{
    public const string ManagerCreated = "manager.created";
    public const string UserRegistered = "user.registered";
    public const string AdmissionStatusChanged = "admission.status.changed";
    public const string ManagerAssigned = "admission.manager.assigned";
}
