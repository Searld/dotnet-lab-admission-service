using AdmissionService.AdmissionService.Abstractions;
using AdmissionService.AdmissionService.DTOs;
using AdmissionService.AdmissionService.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.AdmissionService.Controllers;

[ApiController]
[Route("api/my/admission")]
[Authorize(Roles = "Applicant")]
public class MyAdmissionController(IAdmissionService admissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AdmissionDto>> GetOrCreate()
    {
        var userId = CurrentUser.GetUserId(User);
        return Ok(await admissionService.GetOrCreateMyAdmissionAsync(userId));
    }

    [HttpPost("programs")]
    public async Task<ActionResult<AdmissionDto>> AddProgram([FromBody] AddProgramRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        return Ok(await admissionService.AddProgramAsync(userId, request));
    }

    [HttpDelete("programs/{selectedProgramId:guid}")]
    public async Task<ActionResult<AdmissionDto>> RemoveProgram(Guid selectedProgramId)
    {
        var userId = CurrentUser.GetUserId(User);
        return Ok(await admissionService.RemoveProgramAsync(userId, selectedProgramId));
    }

    [HttpPut("programs/{selectedProgramId:guid}/priority")]
    public async Task<ActionResult<AdmissionDto>> UpdatePriority(
        Guid selectedProgramId,
        [FromBody] UpdateProgramPriorityRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        return Ok(await admissionService.UpdateProgramPriorityAsync(userId, selectedProgramId, request));
    }

    [HttpPut("education-document-level")]
    public async Task<ActionResult<AdmissionDto>> SetEducationDocumentLevel(
        [FromBody] SetEducationDocumentLevelRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        return Ok(await admissionService.SetEducationDocumentLevelAsync(userId, request));
    }
}
