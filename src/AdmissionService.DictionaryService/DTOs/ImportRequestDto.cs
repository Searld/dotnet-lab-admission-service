namespace AdmissionService.DictionaryService.DTOs;


public class ImportRequestDto
{
    public required string ImportType { get; set; } // "EducationLevels", "Faculties", "Programs", "DocumentTypes"
}