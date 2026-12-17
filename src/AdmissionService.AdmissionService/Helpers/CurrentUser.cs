using AdmissionService.Shared;
using AdmissionService.AdmissionService.DTOs;
using System.Security.Claims;

namespace AdmissionService.AdmissionService.Infrastructure;

public static class CurrentUser
{
    public static Guid GetUserId(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(id, out var userId)
            ? userId
            : throw new UnauthorizedAccessException("Invalid user id in token");
    }

    public static ActorContext GetActor(ClaimsPrincipal user) =>
        new(GetUserId(user), GetRole(user));

    private static ActorRole GetRole(ClaimsPrincipal user) =>
        ActorRoles.FromClaim(user.FindFirstValue(ClaimTypes.Role) ?? throw new UnauthorizedAccessException("Role not found in token"));

    public static string? GetAccessToken(HttpContext httpContext)
    {
        var header = httpContext.Request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return header["Bearer ".Length..].Trim();
    }
}
