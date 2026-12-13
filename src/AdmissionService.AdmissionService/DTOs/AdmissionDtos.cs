namespace AdmissionService.AdmissionService.DTOs;

public class AdmissionDto
{
    public Guid Id { get; set; }
    public Guid ApplicantUserId { get; set; }
    public string Status { get; set; } = null!;
    public Guid? AssignedManagerId { get; set; }
    public int? EducationDocumentLevelId { get; set; }
    public bool IsEditable { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<SelectedProgramDto> SelectedPrograms { get; set; } = [];
}

public class SelectedProgramDto
{
    public Guid Id { get; set; }
    public Guid ProgramId { get; set; }
    public int EducationLevelId { get; set; }
    public string ProgramName { get; set; } = null!;
    public string? ProgramCode { get; set; }
    public Guid FacultyId { get; set; }
    public string FacultyName { get; set; } = null!;
    public string EducationLevelName { get; set; } = null!;
    public int Priority { get; set; }
}

public class AddProgramRequest
{
    public Guid ProgramId { get; set; }
}

public class UpdateProgramPriorityRequest
{
    public int Priority { get; set; }
}

public class UpdateAdmissionStatusRequest
{
    public string Status { get; set; } = null!;
}

public class SetEducationDocumentLevelRequest
{
    public int EducationDocumentLevelId { get; set; }
}

public class AssignManagerRequest
{
    public Guid ManagerId { get; set; }
}

public class AdmissionListItemDto
{
    public Guid Id { get; set; }
    public Guid ApplicantUserId { get; set; }
    public string Status { get; set; } = null!;
    public Guid? AssignedManagerId { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<SelectedProgramDto> SelectedPrograms { get; set; } = [];
}

public class AdmissionPagedListDto
{
    public List<AdmissionListItemDto> Items { get; set; } = [];
    public PageInfoDto Pagination { get; set; } = new();
}

public class PageInfoDto
{
    public int Current { get; set; }
    public int Size { get; set; }
    public int Count { get; set; }
}

public class AdmissionListQuery
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 10;
    public string? NameSearch { get; set; }
    public Guid? ProgramId { get; set; }
    public List<Guid>? FacultyIds { get; set; }
    public string? Status { get; set; }
    public bool? UnassignedOnly { get; set; }
    public bool? AssignedToMeOnly { get; set; }
    public string? SortOrder { get; set; } = "desc";
}
