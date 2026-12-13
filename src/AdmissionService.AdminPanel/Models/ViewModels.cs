namespace AdmissionService.AdminPanel.Models;

public class LoginViewModel
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string? Error { get; set; }
}

public class CreateManagerViewModel
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Role { get; set; } = "Manager";
    public string? Message { get; set; }
    public string? Error { get; set; }
}

public class DictionaryViewModel
{
    public List<ImportStatus> Statuses { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
