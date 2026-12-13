using System.Text.Json;

namespace AdmissionService.AdmissionService.Clients;

public class DictionaryApiClient(HttpClient httpClient, ILogger<DictionaryApiClient> logger) : IDictionaryApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<DictionaryProgramDto?> GetProgramByIdAsync(Guid programId, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.GetAsync($"/api/dictionary/programs/{programId}", cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Dictionary service returned {StatusCode} for program {ProgramId}", response.StatusCode, programId);
            return null;
        }

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<DictionaryProgramDto>(content, JsonOptions);
    }

    public async Task<List<DictionaryDocumentTypeDto>> GetDocumentTypesAsync(CancellationToken cancellationToken = default)
    {
        var response = await httpClient.GetAsync("/api/dictionary/document-types", cancellationToken);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<List<DictionaryDocumentTypeDto>>(content, JsonOptions) ?? [];
    }

    public async Task<List<DictionaryEducationLevelDto>> GetEducationLevelsAsync(CancellationToken cancellationToken = default)
    {
        var response = await httpClient.GetAsync("/api/dictionary/education-levels", cancellationToken);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<List<DictionaryEducationLevelDto>>(content, JsonOptions) ?? [];
    }
}
