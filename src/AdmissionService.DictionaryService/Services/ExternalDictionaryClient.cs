using System.Text.Json;
using AdmissionService.DictionaryService.Abstractions;
using AdmissionService.DictionaryService.Entities;
using AdmissionService.DictionaryService.External;
using AdmissionService.DictionaryService.External.Models;

namespace AdmissionService.DictionaryService.Services;

public class ExternalDictionaryClient(HttpClient httpClient, ILogger<ExternalDictionaryClient> logger)
    : IExternalDictionaryClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<List<EducationLevel>> GetEducationLevelsAsync()
    {
        var models = await GetAsync<List<ExternalEducationLevelModel>>("/api/dictionary/education_levels");
        return models.Select(ExternalDictionaryMapper.ToEntity).ToList();
    }

    public async Task<List<Faculty>> GetFacultiesAsync()
    {
        var models = await GetAsync<List<ExternalFacultyModel>>("/api/dictionary/faculties");
        return models.Select(ExternalDictionaryMapper.ToEntity).ToList();
    }

    public async Task<List<ExternalEducationProgramModel>> GetAllProgramModelsAsync(int pageSize = 100)
    {
        var allPrograms = new List<ExternalEducationProgramModel>();
        var page = 1;
        ExternalProgramPagedListModel pageResult;

        do
        {
            pageResult = await GetAsync<ExternalProgramPagedListModel>(
                $"/api/dictionary/programs?page={page}&size={pageSize}");

            if (pageResult.Programs.Count == 0)
            {
                break;
            }

            allPrograms.AddRange(pageResult.Programs);
            page++;
        } while (page <= GetTotalPages(pageResult.Pagination));

        logger.LogInformation("Fetched {Count} programs from external API", allPrograms.Count);
        return allPrograms;
    }

    public async Task<List<EducationProgram>> GetAllProgramsAsync(int pageSize = 100)
    {
        var models = await GetAllProgramModelsAsync(pageSize);
        return models.Select(ExternalDictionaryMapper.ToEntity).ToList();
    }

    public async Task<List<ExternalEducationDocumentTypeModel>> GetDocumentTypeModelsAsync()
    {
        return await GetAsync<List<ExternalEducationDocumentTypeModel>>("/api/dictionary/document_types");
    }

    private async Task<T> GetAsync<T>(string path)
    {
        var response = await httpClient.GetAsync(path);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<T>(content, JsonOptions);

        if (result is null)
        {
            throw new InvalidOperationException($"External API returned empty payload for {path}");
        }

        return result;
    }

    private static int GetTotalPages(ExternalPageInfoModel pagination)
    {
        if (pagination.Size <= 0 || pagination.Count <= 0)
        {
            return pagination.Current;
        }

        return (int)Math.Ceiling(pagination.Count / (double)pagination.Size);
    }
}
