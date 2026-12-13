using AdmissionService.Shared;
using AdmissionService.UserService.Abstractions;
using AdmissionService.UserService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.UserService.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IUserService userService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        var response = await userService.RegisterAsync(request, HttpContext.RequestAborted);
        return CreatedAtAction(nameof(Register), response);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        return Ok(await userService.LoginAsync(request, HttpContext.RequestAborted));
    }

    [HttpPost("refresh-token")]
    public async Task<ActionResult<AuthResponse>> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        return Ok(await userService.RefreshTokenAsync(request, HttpContext.RequestAborted));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        await userService.ChangePasswordAsync(userId, request, HttpContext.RequestAborted);
        return Ok(new { message = "Password changed successfully" });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        await userService.RevokeRefreshTokenAsync(userId, request.RefreshToken, "User logout", HttpContext.RequestAborted);
        return Ok(new { message = "Logged out successfully" });
    }
}
