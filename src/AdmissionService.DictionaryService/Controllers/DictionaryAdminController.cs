using AdmissionService.DictionaryService.Abstractions;
using AdmissionService.DictionaryService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.DictionaryService.Controllers;

[ApiController]
[Route("api/admin/dictionary")]
[Authorize(Roles = "Administrator")]
public class DictionaryAdminController(IDictionaryService dictionaryService) : ControllerBase
{
    [HttpPost("import/education-levels")]
    public async Task<ActionResult<ImportStatusDto>> ImportEducationLevels()
    {
        return Ok(await dictionaryService.ImportEducationLevelsAsync());
    }

    [HttpPost("import/faculties")]
    public async Task<ActionResult<ImportStatusDto>> ImportFaculties()
    {
        return Ok(await dictionaryService.ImportFacultiesAsync());
    }

    [HttpPost("import/programs")]
    public async Task<ActionResult<ImportStatusDto>> ImportPrograms([FromQuery] int? totalPages = null)
    {
        return Ok(await dictionaryService.ImportProgramsAsync(totalPages));
    }

    [HttpPost("import/document-types")]
    public async Task<ActionResult<ImportStatusDto>> ImportDocumentTypes()
    {
        return Ok(await dictionaryService.ImportDocumentTypesAsync());
    }

    [HttpGet("import/status")]
    public async Task<ActionResult<List<ImportStatusDto>>> GetImportStatuses()
    {
        return Ok(await dictionaryService.GetImportStatusesAsync());
    }

    [HttpGet("import/status/{importType}")]
    public async Task<ActionResult<ImportStatusDto>> GetLastImportStatus(string importType)
    {
        var status = await dictionaryService.GetLastImportStatusAsync(importType);
        return status == null
            ? NotFound($"No import status found for type: {importType}")
            : Ok(status);
    }
}
