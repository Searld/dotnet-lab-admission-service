using AdmissionService.UserService.DTOs;

namespace AdmissionService.UserService.Abstractions;

public interface IProfileService
{
    Task<UserProfileDto> GetUserProfileAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<UserProfileDto> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        EditorContext editor,
        string? accessToken = null,
        CancellationToken cancellationToken = default);
}
