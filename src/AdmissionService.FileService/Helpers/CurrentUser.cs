using System.Security.Claims;

namespace AdmissionService.FileService.Infrastructure;

public static class CurrentUser
{
    public static Guid GetUserId(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(id, out var userId)
            ? userId
            : throw new UnauthorizedAccessException();
    }

    public static string GetRole(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Role) ?? throw new UnauthorizedAccessException();
}
