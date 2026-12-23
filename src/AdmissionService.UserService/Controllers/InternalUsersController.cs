using AdmissionService.Shared.Options;
using AdmissionService.UserService.Abstractions;
using AdmissionService.UserService.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AdmissionService.UserService.Controllers;

[ApiController]
[Route("api/internal/users")]
public class InternalUsersController(
    IProfileService profileService,
    IOptions<InternalApiOptions> internalApiOptions) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserProfileDto>> GetUser(
        Guid id,
        [FromHeader(Name = "X-Internal-Api-Key")] string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey != internalApiOptions.Value.ApiKey)
            return Unauthorized();

        return Ok(await profileService.GetUserProfileAsync(id, HttpContext.RequestAborted));
    }
}
