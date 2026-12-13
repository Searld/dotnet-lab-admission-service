namespace AdmissionService.AdmissionService.Clients;

public class DictionaryProgramDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string Language { get; set; } = string.Empty;
    public string EducationForm { get; set; } = string.Empty;
    public DictionaryFacultyDto? Faculty { get; set; }
    public DictionaryEducationLevelDto? EducationLevel { get; set; }
}

public class DictionaryFacultyDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class DictionaryEducationLevelDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class DictionaryDocumentTypeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DictionaryEducationLevelDto EducationLevel { get; set; } = null!;
    public List<DictionaryEducationLevelDto> NextEducationLevels { get; set; } = [];
}

public class DictionaryProgramPagedListDto
{
    public List<DictionaryProgramDto> Programs { get; set; } = [];
}
