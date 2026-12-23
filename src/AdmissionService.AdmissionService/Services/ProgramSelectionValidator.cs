using AdmissionService.AdmissionService.Clients;
using AdmissionService.AdmissionService.Entities;
using AdmissionService.AdmissionService.Exceptions;

namespace AdmissionService.AdmissionService.Services;

public class ProgramSelectionValidator(IDictionaryApiClient dictionaryApiClient)
{
    private const int MaxDistinctEducationLevels = 2;

    public async Task ValidateProgramAdditionAsync(
        AdmissionApplication admission,
        DictionaryProgramDto newProgram,
        CancellationToken cancellationToken = default)
    {
        if (newProgram.EducationLevel is null || newProgram.Faculty is null)
            throw new ValidationException("Program must have faculty and education level");

        var documentTypes = await dictionaryApiClient.GetDocumentTypesAsync(cancellationToken);

        var levelIds = admission.SelectedPrograms
            .Select(p => p.EducationLevelId)
            .Append(newProgram.EducationLevel.Id)
            .Distinct()
            .ToList();

        if (levelIds.Count <= 1) return;

        EnsureCompatibleLevels(levelIds, documentTypes);
        EnsureDocumentAllowsProgram(admission.EducationDocumentLevelId, newProgram.EducationLevel.Id, documentTypes);
    }

    private static void EnsureCompatibleLevels(
        List<int> levelIds, List<DictionaryDocumentTypeDto> documentTypes)
    {
        if (levelIds.Count > MaxDistinctEducationLevels ||
            !AreLevelsCompatible(levelIds[0], levelIds[1], documentTypes))
        {
            throw new ValidationException("Selected programs must belong to compatible education levels");
        }
    }

    private static bool AreLevelsCompatible(int first, int second, List<DictionaryDocumentTypeDto> documentTypes) =>
        IsSameOrAllowedNextLevel(first, second, documentTypes) ||
        IsSameOrAllowedNextLevel(second, first, documentTypes);

    private static void EnsureDocumentAllowsProgram(
        int? documentLevel, int targetLevel, List<DictionaryDocumentTypeDto> documentTypes)
    {
        if (documentLevel.HasValue &&
            !IsSameOrAllowedNextLevel(documentLevel.Value, targetLevel, documentTypes))
        {
            throw new ValidationException("Program education level must match the education document level or be an allowed next level");
        }
    }

    private static bool IsSameOrAllowedNextLevel(int fromId, int toId, List<DictionaryDocumentTypeDto> documentTypes)
    {
        if (fromId == toId) return true;

        return documentTypes
            .Where(dt => dt.EducationLevel.Id == fromId)
            .SelectMany(dt => dt.NextEducationLevels)
            .Any(l => l.Id == toId);
    }
}
