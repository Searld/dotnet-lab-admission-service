using AdmissionService.AdmissionService.DTOs;
using AdmissionService.AdmissionService.Entities;

namespace AdmissionService.AdmissionService.Services;

internal static class AdmissionMapper
{
    internal static AdmissionDto MapAdmission(AdmissionApplication admission) => new()
    {
        Id = admission.Id,
        ApplicantUserId = admission.ApplicantUserId,
        Status = admission.Status.ToString(),
        AssignedManagerId = admission.AssignedManagerId,
        EducationDocumentLevelId = admission.EducationDocumentLevelId,
        IsEditable = admission.IsEditable,
        CreatedAt = admission.CreatedAt,
        UpdatedAt = admission.UpdatedAt,
        SelectedPrograms = admission.SelectedPrograms
            .OrderBy(p => p.Priority)
            .Select(MapProgram)
            .ToList()
    };

    internal static AdmissionListItemDto MapListItem(AdmissionApplication admission) => new()
    {
        Id = admission.Id,
        ApplicantUserId = admission.ApplicantUserId,
        Status = admission.Status.ToString(),
        AssignedManagerId = admission.AssignedManagerId,
        UpdatedAt = admission.UpdatedAt,
        SelectedPrograms = admission.SelectedPrograms
            .OrderBy(p => p.Priority)
            .Select(MapProgram)
            .ToList()
    };

    private static SelectedProgramDto MapProgram(SelectedProgram program) => new()
    {
        Id = program.Id,
        ProgramId = program.ProgramId,
        EducationLevelId = program.EducationLevelId,
        ProgramName = program.ProgramName,
        ProgramCode = program.ProgramCode,
        FacultyId = program.FacultyId,
        FacultyName = program.FacultyName,
        EducationLevelName = program.EducationLevelName,
        Priority = program.Priority
    };
}
