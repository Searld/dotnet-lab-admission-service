using System.Text.Json;
using AdmissionService.Shared.Options;
using Microsoft.Extensions.Options;

namespace AdmissionService.NotificationService.Clients;

public class UserClient(HttpClient httpClient, IOptions<InternalApiOptions> internalApiOptions)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<UserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/internal/users/{userId}");
        request.Headers.Add("X-Internal-Api-Key", internalApiOptions.Value.ApiKey);

        var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<UserDto>(json, JsonOptions);
    }
}

public class UserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}
