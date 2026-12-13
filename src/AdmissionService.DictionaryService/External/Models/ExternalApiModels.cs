using System.Text.Json.Serialization;

namespace AdmissionService.DictionaryService.External.Models;

public class ExternalEducationLevelModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}

public class ExternalFacultyModel
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("createTime")]
    public DateTime CreateTime { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}

public class ExternalEducationProgramModel
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("createTime")]
    public DateTime CreateTime { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("language")]
    public string Language { get; set; } = string.Empty;

    [JsonPropertyName("educationForm")]
    public string EducationForm { get; set; } = string.Empty;

    [JsonPropertyName("faculty")]
    public ExternalFacultyModel Faculty { get; set; } = null!;

    [JsonPropertyName("educationLevel")]
    public ExternalEducationLevelModel EducationLevel { get; set; } = null!;
}

public class ExternalPageInfoModel
{
    [JsonPropertyName("size")]
    public int Size { get; set; }

    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("current")]
    public int Current { get; set; }
}

public class ExternalProgramPagedListModel
{
    [JsonPropertyName("programs")]
    public List<ExternalEducationProgramModel> Programs { get; set; } = [];

    [JsonPropertyName("pagination")]
    public ExternalPageInfoModel Pagination { get; set; } = new();
}

public class ExternalEducationDocumentTypeModel
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("createTime")]
    public DateTime CreateTime { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("educationLevel")]
    public ExternalEducationLevelModel EducationLevel { get; set; } = null!;

    [JsonPropertyName("nextEducationLevels")]
    public List<ExternalEducationLevelModel>? NextEducationLevels { get; set; }
}
