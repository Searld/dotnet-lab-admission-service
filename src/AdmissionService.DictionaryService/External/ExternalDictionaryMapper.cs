using AdmissionService.DictionaryService.Entities;
using AdmissionService.DictionaryService.External.Models;

namespace AdmissionService.DictionaryService.External;

public static class ExternalDictionaryMapper
{
    public static EducationLevel ToEntity(ExternalEducationLevelModel model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    public static Faculty ToEntity(ExternalFacultyModel model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        CreatedAt = model.CreateTime.ToUniversalTime(),
        UpdatedAt = DateTime.UtcNow
    };

    public static EducationProgram ToEntity(ExternalEducationProgramModel model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        Code = model.Code,
        Language = model.Language,
        EducationForm = model.EducationForm,
        FacultyId = model.Faculty.Id,
        EducationLevelId = model.EducationLevel.Id,
        CreatedAt = model.CreateTime.ToUniversalTime(),
        UpdatedAt = DateTime.UtcNow
    };

    public static EducationDocumentType ToEntity(ExternalEducationDocumentTypeModel model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        EducationLevelId = model.EducationLevel.Id,
        CreatedAt = model.CreateTime.ToUniversalTime(),
        UpdatedAt = DateTime.UtcNow
    };
}
