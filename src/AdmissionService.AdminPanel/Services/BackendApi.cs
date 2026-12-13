using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AdmissionService.AdminPanel.Models;

namespace AdmissionService.AdminPanel.Services;

public class BackendApi(
    IHttpClientFactory httpClientFactory,
    IHttpContextAccessor httpContextAccessor)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private string? Token => httpContextAccessor.HttpContext?.Session.GetString(SessionKeys.Token);

    public async Task<AuthResponse?> LoginAsync(string email, string password)
    {
        var client = httpClientFactory.CreateClient("user");
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
    }

    public async Task<string?> CreateManagerAsync(CreateManagerViewModel model)
    {
        var response = await SendAsync(HttpMethod.Post, "user", "/api/managers", new
        {
            model.Email,
            model.Password,
            model.FirstName,
            model.LastName,
            model.Role
        });
        return response.IsSuccessStatusCode ? null : await ReadErrorAsync(response);
    }

    public async Task<List<ImportStatus>> GetImportStatusesAsync()
    {
        var response = await SendAsync(HttpMethod.Get, "dictionary", "/api/admin/dictionary/import/status");
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<List<ImportStatus>>(JsonOptions) ?? []
            : [];
    }

    public async Task<string?> ImportDictionaryAsync(string type)
    {
        var response = await SendAsync(HttpMethod.Post, "dictionary", $"/api/admin/dictionary/import/{type}");
        return response.IsSuccessStatusCode ? null : await ReadErrorAsync(response);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string clientName, string path, object? body = null)
    {
        var client = httpClientFactory.CreateClient(clientName);
        var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrEmpty(Token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var err = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
            if (err.TryGetProperty("message", out var msg))
            {
                return msg.GetString() ?? response.ReasonPhrase ?? "Ошибка API";
            }
        }
        catch
        {
            // ignore
        }

        return response.ReasonPhrase ?? "Ошибка API";
    }
}
