using AdmissionService.Shared;
using AdmissionService.UserService.Abstractions;
using AdmissionService.UserService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.UserService.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Manager,HeadManager,Administrator")]
public class UsersController(IProfileService profileService) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserProfileDto>> GetUser(Guid id)
    {
        return Ok(await profileService.GetUserProfileAsync(id, HttpContext.RequestAborted));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserProfileDto>> UpdateApplicant(Guid id, [FromBody] UpdateProfileRequest request)
    {
        var editorId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        var token = CurrentUser.GetAccessToken(HttpContext);

        return Ok(await profileService.UpdateProfileAsync(id, request, new EditorContext(editorId, role), token, HttpContext.RequestAborted));
    }
}
