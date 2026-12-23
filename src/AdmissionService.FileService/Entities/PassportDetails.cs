namespace AdmissionService.FileService.Entities;

public sealed record PassportDetails
{
    public string Series { get; init; } = string.Empty;
    public string Number { get; init; } = string.Empty;
    public string IssuedBy { get; init; } = string.Empty;
    public DateTime IssueDate { get; init; }
    public string? DepartmentCode { get; init; }
}
