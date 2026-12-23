using AdmissionService.Shared;

namespace AdmissionService.UserService.DTOs;

public sealed record EditorContext(Guid UserId, ActorRole Role);
