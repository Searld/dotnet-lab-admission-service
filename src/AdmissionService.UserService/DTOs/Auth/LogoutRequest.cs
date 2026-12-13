namespace AdmissionService.UserService.DTOs;

public class LogoutRequest
{
    public required string RefreshToken { get; set; }
}