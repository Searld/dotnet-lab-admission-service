using AdmissionService.Shared;
namespace AdmissionService.AdmissionService.DTOs;

public sealed record ActorContext(Guid UserId, ActorRole Role);
