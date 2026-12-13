namespace AdmissionService.DictionaryService.DTOs;

public class ProgramPagedListDto
{
    public List<ProgramDto>? Programs { get; set; }
    public PageInfoDto? Pagination { get; set; }
}