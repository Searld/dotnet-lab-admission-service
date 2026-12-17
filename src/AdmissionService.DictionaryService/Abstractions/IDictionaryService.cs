using AdmissionService.DictionaryService.DTOs;

namespace AdmissionService.DictionaryService.Abstractions;

public interface IDictionaryService
{
    Task<List<EducationLevelDto>> GetEducationLevelsAsync();
    Task<List<FacultyDto>> GetFacultiesAsync();
    Task<ProgramPagedListDto> GetProgramsAsync(ProgramQuery options);
    Task<ProgramDto?> GetProgramByIdAsync(Guid programId);
    Task<List<EducationDocumentTypeDto>> GetDocumentTypesAsync();

    Task<ImportStatusDto> ImportEducationLevelsAsync();
    Task<ImportStatusDto> ImportFacultiesAsync();
    Task<ImportStatusDto> ImportProgramsAsync(int? totalPages = null);
    Task<ImportStatusDto> ImportDocumentTypesAsync();

    Task<List<ImportStatusDto>> GetImportStatusesAsync();
    Task<ImportStatusDto?> GetLastImportStatusAsync(string importType);
}
