using AdmissionService.AdmissionService.Abstractions;
using AdmissionService.AdmissionService.DTOs;
using AdmissionService.AdmissionService.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.AdmissionService.Controllers;

[ApiController]
[Route("api/admissions")]
[Authorize(Roles = "Manager,HeadManager,Administrator")]
public class AdmissionsController(IAdmissionService admissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AdmissionPagedListDto>> GetList([FromQuery] AdmissionListQuery query)
    {
        var userId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        var token = CurrentUser.GetAccessToken(HttpContext);
        return Ok(await admissionService.GetAdmissionsAsync(userId, role, query, token, HttpContext.RequestAborted));
    }

    [HttpGet("by-applicant/{applicantUserId:guid}")]
    public async Task<ActionResult<AdmissionDto>> GetByApplicant(Guid applicantUserId)
    {
        var userId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        return Ok(await admissionService.GetAdmissionByApplicantUserIdAsync(applicantUserId, userId, role));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AdmissionDto>> GetById(Guid id)
    {
        var userId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        var token = CurrentUser.GetAccessToken(HttpContext);
        return Ok(await admissionService.GetAdmissionAsync(id, userId, role, token));
    }

    [HttpPost("{id:guid}/take")]
    [Authorize(Roles = "Manager")]
    public async Task<ActionResult<AdmissionDto>> Take(Guid id)
    {
        var managerId = CurrentUser.GetUserId(User);
        return Ok(await admissionService.TakeAdmissionAsync(id, managerId));
    }

    [HttpPost("{id:guid}/release")]
    [Authorize(Roles = "Manager")]
    public async Task<ActionResult<AdmissionDto>> Release(Guid id)
    {
        var managerId = CurrentUser.GetUserId(User);
        return Ok(await admissionService.ReleaseAdmissionAsync(id, managerId));
    }

    [HttpPost("{id:guid}/assign-manager")]
    [Authorize(Roles = "HeadManager,Administrator")]
    public async Task<ActionResult<AdmissionDto>> AssignManager(Guid id, [FromBody] AssignManagerRequest request)
    {
        return Ok(await admissionService.AssignManagerAsync(id, request.ManagerId));
    }

    [HttpPut("by-applicant/{applicantUserId:guid}/education-document-level")]
    public async Task<ActionResult<AdmissionDto>> SetEducationDocumentLevel(
        Guid applicantUserId,
        [FromBody] SetEducationDocumentLevelRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        return Ok(await admissionService.SetEducationDocumentLevelForApplicantAsync(
            applicantUserId, userId, role, request));
    }

    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<AdmissionDto>> UpdateStatus(Guid id, [FromBody] UpdateAdmissionStatusRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        return Ok(await admissionService.UpdateStatusAsync(id, userId, role, request));
    }

    [HttpDelete("{id:guid}/programs/{selectedProgramId:guid}")]
    public async Task<ActionResult<AdmissionDto>> RemoveProgram(Guid id, Guid selectedProgramId)
    {
        var userId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        return Ok(await admissionService.RemoveProgramForAdmissionAsync(id, selectedProgramId, userId, role));
    }

    [HttpPut("{id:guid}/programs/{selectedProgramId:guid}/priority")]
    public async Task<ActionResult<AdmissionDto>> UpdateProgramPriority(
        Guid id,
        Guid selectedProgramId,
        [FromBody] UpdateProgramPriorityRequest request)
    {
        var userId = CurrentUser.GetUserId(User);
        var role = CurrentUser.GetRole(User);
        return Ok(await admissionService.UpdateProgramPriorityForAdmissionAsync(id, selectedProgramId, userId, role, request));
    }
}
