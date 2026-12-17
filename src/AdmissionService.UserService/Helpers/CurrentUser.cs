using System.Security.Claims;

namespace AdmissionService.Shared;

public static class CurrentUser
{
    public static Guid GetUserId(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(id, out var userId) ? userId : throw new UnauthorizedAccessException();
    }

    public static ActorRole GetRole(ClaimsPrincipal user) =>
        ActorRoles.FromClaim(user.FindFirstValue(ClaimTypes.Role) ?? throw new UnauthorizedAccessException());

    public static string GetAccessToken(HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Bearer token is required");
        }

        return header["Bearer ".Length..].Trim();
    }
}
