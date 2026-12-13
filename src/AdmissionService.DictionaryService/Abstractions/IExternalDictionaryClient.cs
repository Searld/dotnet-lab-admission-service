using AdmissionService.DictionaryService.Entities;
using AdmissionService.DictionaryService.External.Models;

namespace AdmissionService.DictionaryService.Abstractions;

public interface IExternalDictionaryClient
{
    Task<List<EducationLevel>> GetEducationLevelsAsync();
    Task<List<Faculty>> GetFacultiesAsync();
    Task<List<ExternalEducationProgramModel>> GetAllProgramModelsAsync(int pageSize = 100);
    Task<List<EducationProgram>> GetAllProgramsAsync(int pageSize = 100);
    Task<List<ExternalEducationDocumentTypeModel>> GetDocumentTypeModelsAsync();
}
