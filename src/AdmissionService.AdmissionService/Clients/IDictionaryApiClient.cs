namespace AdmissionService.AdmissionService.Clients;

public interface IDictionaryApiClient
{
    Task<DictionaryProgramDto?> GetProgramByIdAsync(Guid programId, CancellationToken cancellationToken = default);
    Task<List<DictionaryDocumentTypeDto>> GetDocumentTypesAsync(CancellationToken cancellationToken = default);
    Task<List<DictionaryEducationLevelDto>> GetEducationLevelsAsync(CancellationToken cancellationToken = default);
}
