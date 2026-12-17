using AdmissionService.DictionaryService.Abstractions;
using AdmissionService.DictionaryService.DTOs;
using AdmissionService.DictionaryService.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.DictionaryService.Controllers;

[ApiController]
[Route("api/dictionary")]
public class DictionaryController(IDictionaryService dictionaryService) : ControllerBase
{
    private const int MaxPageSize = 100;

    [HttpGet("education-levels")]
    public async Task<ActionResult<List<EducationLevelDto>>> GetEducationLevels()
    {
        return Ok(await dictionaryService.GetEducationLevelsAsync());
    }

    [HttpGet("faculties")]
    public async Task<ActionResult<List<FacultyDto>>> GetFaculties()
    {
        return Ok(await dictionaryService.GetFacultiesAsync());
    }

    [HttpGet("programs")]
    public async Task<ActionResult<ProgramPagedListDto>> GetPrograms(
        [FromQuery] int page = 1,
        [FromQuery] int size = 10,
        [FromQuery] Guid? facultyId = null,
        [FromQuery] int? educationLevelId = null,
        [FromQuery] string? educationForm = null,
        [FromQuery] string? language = null,
        [FromQuery] string? search = null)
    {
        if (page < 1)
            throw new ValidationException("Page must be >= 1");
        if (size < 1 || size > MaxPageSize)
            throw new ValidationException($"Size must be between 1 and {MaxPageSize}");

        return Ok(await dictionaryService.GetProgramsAsync(page, size, facultyId, educationLevelId, educationForm, language, search));
    }

    [HttpGet("programs/{id:guid}")]
    public async Task<ActionResult<ProgramDto>> GetProgramById(Guid id)
    {
        var program = await dictionaryService.GetProgramByIdAsync(id);
        return program is null ? NotFound() : Ok(program);
    }

    [HttpGet("document-types")]
    public async Task<ActionResult<List<EducationDocumentTypeDto>>> GetDocumentTypes()
    {
        return Ok(await dictionaryService.GetDocumentTypesAsync());
    }
}
