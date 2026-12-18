using AdmissionService.UserService.Abstractions;
using AdmissionService.UserService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.UserService.Controllers;

[ApiController]
[Route("api/managers")]
[Authorize]
public class ManagerController(IManagerService managerService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "HeadManager,Administrator")]
    public async Task<ActionResult<List<ManagerDto>>> GetAllManagers()
    {
        return Ok(await managerService.GetAllManagersAsync(HttpContext.RequestAborted));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "HeadManager,Administrator")]
    public async Task<ActionResult<ManagerDto>> GetManager(Guid id)
    {
        return Ok(await managerService.GetManagerByIdAsync(id, HttpContext.RequestAborted));
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    public async Task<ActionResult<ManagerDto>> CreateManager([FromBody] CreateManagerRequest request)
    {
        var manager = await managerService.CreateManagerAsync(request, HttpContext.RequestAborted);
        return CreatedAtAction(nameof(GetManager), new { id = manager.Id }, manager);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Administrator")]
    public async Task<ActionResult<ManagerDto>> UpdateManager(Guid id, [FromBody] UpdateManagerRequest request)
    {
        return Ok(await managerService.UpdateManagerAsync(id, request, HttpContext.RequestAborted));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> DeleteManager(Guid id)
    {
        await managerService.DeactivateManagerAsync(id, HttpContext.RequestAborted);
        return NoContent();
    }
}
