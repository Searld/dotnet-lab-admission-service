using AdmissionService.AdmissionService.DTOs;

namespace AdmissionService.AdmissionService.Abstractions;

public interface IAdmissionService
{
    Task<AdmissionDto> GetOrCreateMyAdmissionAsync(Guid applicantUserId, CancellationToken cancellationToken = default);
    Task<AdmissionDto> GetMyAdmissionAsync(Guid applicantUserId, CancellationToken cancellationToken = default);
    Task<AdmissionDto> AddProgramAsync(Guid applicantUserId, AddProgramRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionDto> RemoveProgramAsync(Guid applicantUserId, Guid selectedProgramId, CancellationToken cancellationToken = default);
    Task<AdmissionDto> UpdateProgramPriorityAsync(Guid applicantUserId, Guid selectedProgramId, UpdateProgramPriorityRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionDto> SetEducationDocumentLevelAsync(Guid applicantUserId, SetEducationDocumentLevelRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionDto> SetEducationDocumentLevelForApplicantAsync(
        Guid applicantUserId,
        ActorContext actor,
        SetEducationDocumentLevelRequest request,
        CancellationToken cancellationToken = default);

    Task<AdmissionDto> GetAdmissionAsync(Guid admissionId, ActorContext actor, string? accessToken, CancellationToken cancellationToken = default);
    Task<AdmissionDto> GetAdmissionByApplicantUserIdAsync(Guid applicantUserId, ActorContext actor, CancellationToken cancellationToken = default);
    Task<AdmissionPagedListDto> GetAdmissionsAsync(ActorContext actor, AdmissionListQuery query, string? accessToken = null, CancellationToken cancellationToken = default);
    Task<AdmissionDto> TakeAdmissionAsync(Guid admissionId, Guid managerId, CancellationToken cancellationToken = default);
    Task<AdmissionDto> ReleaseAdmissionAsync(Guid admissionId, Guid managerId, CancellationToken cancellationToken = default);
    Task<AdmissionDto> AssignManagerAsync(Guid admissionId, Guid managerId, CancellationToken cancellationToken = default);
    Task<AdmissionDto> UpdateStatusAsync(Guid admissionId, ActorContext actor, UpdateAdmissionStatusRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionDto> RemoveProgramForAdmissionAsync(Guid admissionId, Guid selectedProgramId, ActorContext actor, CancellationToken cancellationToken = default);
    Task<AdmissionDto> UpdateProgramPriorityForAdmissionAsync(Guid admissionId, Guid selectedProgramId, ActorContext actor, UpdateProgramPriorityRequest request, CancellationToken cancellationToken = default);
}
