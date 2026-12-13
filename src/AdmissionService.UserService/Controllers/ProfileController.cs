using AdmissionService.Shared;
using AdmissionService.UserService.Abstractions;
using AdmissionService.UserService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.UserService.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize]
public class ProfileController(IUserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<UserProfileDto>> GetProfile()
    {
        var userId = CurrentUser.GetUserId(User);
        return Ok(await userService.GetUserProfileAsync(userId, HttpContext.RequestAborted));
    }

    [HttpPut]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        var token = CurrentUser.GetAccessToken(HttpContext);

        return Ok(await userService.UpdateProfileAsync(userId, request, userId, role, token, HttpContext.RequestAborted));
    }
}
