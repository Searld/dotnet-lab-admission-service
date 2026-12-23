using AdmissionService.Shared;
using AdmissionService.FileService.Abstractions;
using AdmissionService.FileService.DTOs;
using AdmissionService.FileService.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.FileService.Controllers;

[ApiController]
[Route("api/my/documents")]
[Authorize(Roles = "Applicant")]
public class MyDocumentsController(IDocumentService documentService) : ControllerBase
{
    [HttpGet("passport")]
    public async Task<ActionResult<PassportDocumentDto>> GetPassport()
    {
        var doc = await documentService.GetPassportAsync(Ctx());
        return doc is null ? NotFound() : Ok(doc);
    }

    [HttpPut("passport")]
    public async Task<ActionResult<PassportDocumentDto>> UpsertPassport([FromBody] UpsertPassportRequest request)
        => Ok(await documentService.UpsertPassportAsync(Ctx(), request));

    [HttpPost("passport/scan")]
    public async Task<ActionResult<DocumentScanDto>> UploadPassportScan(IFormFile file)
        => Ok(await documentService.UploadPassportScanAsync(Ctx(), file));

    [HttpGet("passport/scan")]
    public async Task<IActionResult> DownloadPassportScan()
    {
        var (stream, contentType, fileName) = await documentService.DownloadPassportScanAsync(Ctx());
        return File(stream, contentType, fileName);
    }

    [HttpDelete("passport/scan")]
    public async Task<IActionResult> DeletePassportScan()
    {
        await documentService.DeletePassportScanAsync(Ctx());
        return NoContent();
    }

    [HttpGet("education")]
    public async Task<ActionResult<EducationDocumentDto>> GetEducation()
    {
        var doc = await documentService.GetEducationDocumentAsync(Ctx());
        return doc is null ? NotFound() : Ok(doc);
    }

    [HttpPut("education")]
    public async Task<ActionResult<EducationDocumentDto>> UpsertEducation([FromBody] UpsertEducationDocumentRequest request)
        => Ok(await documentService.UpsertEducationDocumentAsync(Ctx(), request));

    [HttpPost("education/scan")]
    public async Task<ActionResult<DocumentScanDto>> UploadEducationScan(IFormFile file)
        => Ok(await documentService.UploadEducationScanAsync(Ctx(), file));

    [HttpGet("education/scan")]
    public async Task<IActionResult> DownloadEducationScan()
    {
        var (stream, contentType, fileName) = await documentService.DownloadEducationScanAsync(Ctx());
        return File(stream, contentType, fileName);
    }

    [HttpDelete("education/scan")]
    public async Task<IActionResult> DeleteEducationScan()
    {
        await documentService.DeleteEducationScanAsync(Ctx());
        return NoContent();
    }

    private DocumentContext Ctx()
    {
        var userId = CurrentUser.GetUserId(User);
        return new DocumentContext(userId, userId, ActorRole.Applicant);
    }
}
