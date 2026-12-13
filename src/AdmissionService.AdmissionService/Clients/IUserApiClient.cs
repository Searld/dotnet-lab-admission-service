namespace AdmissionService.AdmissionService.Clients;

public interface IUserApiClient
{
    Task<UserProfileDto?> GetUserProfileAsync(Guid userId, string accessToken, CancellationToken cancellationToken = default);
}

public class UserProfileDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Patronymic { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime? BirthDate { get; set; }
    public string? Gender { get; set; }
    public string? Citizenship { get; set; }
    public string Role { get; set; } = string.Empty;
}
