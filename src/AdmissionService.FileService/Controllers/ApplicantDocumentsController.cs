using AdmissionService.FileService.Abstractions;
using AdmissionService.FileService.DTOs;
using AdmissionService.FileService.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.FileService.Controllers;

[ApiController]
[Route("api/applicants/{applicantUserId:guid}/documents")]
[Authorize(Roles = "Manager,HeadManager,Administrator")]
public class ApplicantDocumentsController(IDocumentService documentService) : ControllerBase
{
    [HttpGet("passport")]
    public async Task<ActionResult<PassportDocumentDto>> GetPassport(Guid applicantUserId)
    {
        var doc = await documentService.GetPassportAsync(Ctx(applicantUserId));
        return doc is null ? NotFound() : Ok(doc);
    }

    [HttpPut("passport")]
    public async Task<ActionResult<PassportDocumentDto>> UpsertPassport(Guid applicantUserId, [FromBody] UpsertPassportRequest request)
        => Ok(await documentService.UpsertPassportAsync(Ctx(applicantUserId), request));

    [HttpPost("passport/scan")]
    public async Task<ActionResult<DocumentScanDto>> UploadPassportScan(Guid applicantUserId, IFormFile file)
        => Ok(await documentService.UploadPassportScanAsync(Ctx(applicantUserId), file));

    [HttpGet("passport/scan")]
    public async Task<IActionResult> DownloadPassportScan(Guid applicantUserId)
    {
        var (stream, contentType, fileName) = await documentService.DownloadPassportScanAsync(Ctx(applicantUserId));
        return File(stream, contentType, fileName);
    }

    [HttpDelete("passport/scan")]
    public async Task<IActionResult> DeletePassportScan(Guid applicantUserId)
    {
        await documentService.DeletePassportScanAsync(Ctx(applicantUserId));
        return NoContent();
    }

    [HttpGet("education")]
    public async Task<ActionResult<EducationDocumentDto>> GetEducation(Guid applicantUserId)
    {
        var doc = await documentService.GetEducationDocumentAsync(Ctx(applicantUserId));
        return doc is null ? NotFound() : Ok(doc);
    }

    [HttpPut("education")]
    public async Task<ActionResult<EducationDocumentDto>> UpsertEducation(Guid applicantUserId, [FromBody] UpsertEducationDocumentRequest request)
        => Ok(await documentService.UpsertEducationDocumentAsync(Ctx(applicantUserId), request));

    [HttpPost("education/scan")]
    public async Task<ActionResult<DocumentScanDto>> UploadEducationScan(Guid applicantUserId, IFormFile file)
        => Ok(await documentService.UploadEducationScanAsync(Ctx(applicantUserId), file));

    [HttpGet("education/scan")]
    public async Task<IActionResult> DownloadEducationScan(Guid applicantUserId)
    {
        var (stream, contentType, fileName) = await documentService.DownloadEducationScanAsync(Ctx(applicantUserId));
        return File(stream, contentType, fileName);
    }

    [HttpDelete("education/scan")]
    public async Task<IActionResult> DeleteEducationScan(Guid applicantUserId)
    {
        await documentService.DeleteEducationScanAsync(Ctx(applicantUserId));
        return NoContent();
    }

    private DocumentContext Ctx(Guid applicantUserId) =>
        new(applicantUserId, CurrentUser.GetUserId(User), CurrentUser.GetRole(User));
}
