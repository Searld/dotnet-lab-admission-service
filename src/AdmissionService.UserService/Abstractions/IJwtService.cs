using AdmissionService.UserService.Entities;

namespace AdmissionService.UserService.Abstractions;

public interface IJwtService
{
    string GenerateAccessToken(User user);
    
    string GenerateRefreshToken();
}