namespace AdmissionService.FileService.Entities;

public abstract class ApplicantDocument
{
    public Guid Id { get; set; }
    public Guid ApplicantUserId { get; set; }
    public DocumentKind DocumentKind { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public DocumentScan? Scan { get; private set; }

    public void AttachScan(DocumentScan scan)
    {
        Scan = scan;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveScan()
    {
        Scan = null;
        UpdatedAt = DateTime.UtcNow;
    }

    protected ApplicantDocument()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }
}

public class PassportDocument : ApplicantDocument
{
    public string Series { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string IssuedBy { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public string? DepartmentCode { get; set; }

    public PassportDocument()
    {
        DocumentKind = DocumentKind.Passport;
    }
}

public class EducationDocument : ApplicantDocument
{
    public string InstitutionName { get; set; } = string.Empty;
    public int GraduationYear { get; set; }
    public Guid EducationDocumentTypeId { get; set; }
    public int EducationLevelId { get; set; }
    public string EducationDocumentTypeName { get; set; } = string.Empty;

    public EducationDocument()
    {
        DocumentKind = DocumentKind.Education;
    }
}

public class DocumentScan
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }

    public ApplicantDocument? Document { get; set; }

    public DocumentScan()
    {
        Id = Guid.NewGuid();
        UploadedAt = DateTime.UtcNow;
    }
}
