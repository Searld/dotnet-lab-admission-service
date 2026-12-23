using AdmissionService.Shared;
using AdmissionService.UserService.Abstractions;
using AdmissionService.UserService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.UserService.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize]
public class ProfileController(IProfileService profileService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<UserProfileDto>> GetProfile()
    {
        var userId = CurrentUser.GetUserId(User);
        return Ok(await profileService.GetUserProfileAsync(userId, HttpContext.RequestAborted));
    }

    [HttpPut]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        var token = CurrentUser.GetAccessToken(HttpContext);

        return Ok(await profileService.UpdateProfileAsync(userId, request, new EditorContext(userId, role), token, HttpContext.RequestAborted));
    }
}
