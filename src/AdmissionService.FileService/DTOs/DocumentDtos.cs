using AdmissionService.FileService.Entities;
using AdmissionService.Shared;

namespace AdmissionService.FileService.DTOs;

public record DocumentContext(Guid ApplicantUserId, Guid CurrentUserId, ActorRole Role);

public class PassportDocumentDto
{
    public Guid Id { get; set; }
    public string Series { get; set; } = null!;
    public string Number { get; set; } = null!;
    public string IssuedBy { get; set; } = null!;
    public DateTime IssueDate { get; set; }
    public string? DepartmentCode { get; set; }
    public DocumentScanDto? Scan { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class EducationDocumentDto
{
    public Guid Id { get; set; }
    public string InstitutionName { get; set; } = null!;
    public int GraduationYear { get; set; }
    public Guid EducationDocumentTypeId { get; set; }
    public string EducationDocumentTypeName { get; set; } = null!;
    public int EducationLevelId { get; set; }
    public DocumentScanDto? Scan { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class DocumentScanDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = null!;
    public string ContentType { get; set; } = null!;
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class UpsertPassportRequest
{
    public string Series { get; set; } = null!;
    public string Number { get; set; } = null!;
    public string IssuedBy { get; set; } = null!;
    public DateTime IssueDate { get; set; }
    public string? DepartmentCode { get; set; }

    public PassportDetails ToDetails() => new()
    {
        Series = Series,
        Number = Number,
        IssuedBy = IssuedBy,
        IssueDate = IssueDate,
        DepartmentCode = DepartmentCode
    };
}

public class UpsertEducationDocumentRequest
{
    public string InstitutionName { get; set; } = null!;
    public int GraduationYear { get; set; }
    public Guid EducationDocumentTypeId { get; set; }
    public string EducationDocumentTypeName { get; set; } = null!;
    public int EducationLevelId { get; set; }
}

public class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
}
