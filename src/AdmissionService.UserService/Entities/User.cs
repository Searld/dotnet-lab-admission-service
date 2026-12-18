using AdmissionService.UserService.Entities.Enums;

namespace AdmissionService.UserService.Entities;

public class User
{
    public Guid Id { get; set; }
    
    public required string Email { get; set; }
    
    public required string PasswordHash { get; set; }
    
    public string FirstName { get; set; } = string.Empty;
    
    public string LastName { get; set; } = string.Empty;

    public string? Patronymic { get; set; }
    
    public string? PhoneNumber { get; set; }
    
    public DateTime? BirthDate { get; set; }
    
    public string? Gender { get; set; }
    
    public string? Citizenship { get; set; }
    
    public UserRole Role { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime UpdatedAt { get; set; }
    
    public bool IsActive { get; private set; } = true;

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public User()
    {
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }
}
