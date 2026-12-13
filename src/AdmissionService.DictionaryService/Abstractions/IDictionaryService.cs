using AdmissionService.DictionaryService.DTOs;

namespace AdmissionService.DictionaryService.Abstractions;

public interface IDictionaryService
{
    Task<List<EducationLevelDto>> GetEducationLevelsAsync();
    Task<List<FacultyDto>> GetFacultiesAsync();
    Task<ProgramPagedListDto> GetProgramsAsync(
        int page = 1,
        int size = 10,
        Guid? facultyId = null,
        int? educationLevelId = null,
        string? educationForm = null,
        string? language = null,
        string? search = null);
    Task<ProgramDto?> GetProgramByIdAsync(Guid programId);
    Task<List<EducationDocumentTypeDto>> GetDocumentTypesAsync();

    Task<ImportStatusDto> ImportEducationLevelsAsync();
    Task<ImportStatusDto> ImportFacultiesAsync();
    Task<ImportStatusDto> ImportProgramsAsync(int? totalPages = null);
    Task<ImportStatusDto> ImportDocumentTypesAsync();

    Task<List<ImportStatusDto>> GetImportStatusesAsync();
    Task<ImportStatusDto?> GetLastImportStatusAsync(string importType);
}
