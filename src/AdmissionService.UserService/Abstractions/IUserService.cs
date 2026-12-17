using AdmissionService.Shared;
using AdmissionService.UserService.DTOs;

namespace AdmissionService.UserService.Abstractions;

public interface IUserService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);

    Task<UserProfileDto> GetUserProfileAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<UserProfileDto> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        Guid editorUserId,
        ActorRole editorRole,
        string? accessToken = null,
        CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);

    Task RevokeRefreshTokenAsync(Guid userId, string refreshToken, string reason = "User logout", CancellationToken cancellationToken = default);
}
