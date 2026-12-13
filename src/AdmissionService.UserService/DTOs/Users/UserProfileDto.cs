namespace AdmissionService.UserService.DTOs;

public class UserProfileDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? Patronymic { get; set; }
    public string PhoneNumber { get; set; } = null!;
    public DateTime? BirthDate { get; set; }
    public string? Gender { get; set; }
    public string? Citizenship { get; set; }
    public string Role { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
