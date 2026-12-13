using AdmissionService.FileService.Abstractions;
using AdmissionService.FileService.Data;
using AdmissionService.FileService.DTOs;
using AdmissionService.FileService.Entities;
using AdmissionService.FileService.Exceptions;
using AdmissionService.FileService.Options;
using AdmissionService.FileService.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AdmissionService.FileService.Services;

public class DocumentAppService(
    FileServiceDbContext dbContext,
    IFileStorage fileStorage,
    IOptions<StorageOptions> storageOptions) : IDocumentService
{
    public async Task<PassportDocumentDto?> GetPassportAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<PassportDocument>()
            .AsNoTracking()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken);
        return document is null ? null : MapPassport(document);
    }

    public async Task<PassportDocumentDto> UpsertPassportAsync(DocumentContext ctx, UpsertPassportRequest request, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);

        var document = await dbContext.Documents
            .OfType<PassportDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken);

        if (document is null)
        {
            document = new PassportDocument { ApplicantUserId = ctx.ApplicantUserId };
            dbContext.Documents.Add(document);
        }

        document.Series = request.Series;
        document.Number = request.Number;
        document.IssuedBy = request.IssuedBy;
        document.IssueDate = request.IssueDate;
        document.DepartmentCode = request.DepartmentCode;
        document.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapPassport(document);
    }

    public async Task<DocumentScanDto> UploadPassportScanAsync(DocumentContext ctx, IFormFile file, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await GetOrCreateDocumentAsync<PassportDocument>(ctx.ApplicantUserId, cancellationToken);
        return await UploadScanAsync(document, file, cancellationToken);
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> DownloadPassportScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<PassportDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("PassportDocument", ctx.ApplicantUserId);
        return await DownloadScanAsync(document.Scan);
    }

    public async Task DeletePassportScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<PassportDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("PassportDocument", ctx.ApplicantUserId);
        await DeleteScanAsync(document, cancellationToken);
    }

    public async Task<EducationDocumentDto?> GetEducationDocumentAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<EducationDocument>()
            .AsNoTracking()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken);
        return document is null ? null : MapEducation(document);
    }

    public async Task<EducationDocumentDto> UpsertEducationDocumentAsync(DocumentContext ctx, UpsertEducationDocumentRequest request, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);

        var document = await dbContext.Documents
            .OfType<EducationDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken);

        if (document is null)
        {
            document = new EducationDocument { ApplicantUserId = ctx.ApplicantUserId };
            dbContext.Documents.Add(document);
        }

        document.InstitutionName = request.InstitutionName;
        document.GraduationYear = request.GraduationYear;
        document.EducationDocumentTypeId = request.EducationDocumentTypeId;
        document.EducationDocumentTypeName = request.EducationDocumentTypeName;
        document.EducationLevelId = request.EducationLevelId;
        document.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapEducation(document);
    }

    public async Task<DocumentScanDto> UploadEducationScanAsync(DocumentContext ctx, IFormFile file, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await GetOrCreateDocumentAsync<EducationDocument>(ctx.ApplicantUserId, cancellationToken);
        return await UploadScanAsync(document, file, cancellationToken);
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> DownloadEducationScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<EducationDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("EducationDocument", ctx.ApplicantUserId);
        return await DownloadScanAsync(document.Scan);
    }

    public async Task DeleteEducationScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<EducationDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("EducationDocument", ctx.ApplicantUserId);
        await DeleteScanAsync(document, cancellationToken);
    }

    private static void EnsureCanAccess(DocumentContext ctx)
    {
        if (ctx.Role == "Applicant" && ctx.ApplicantUserId != ctx.CurrentUserId)
            throw new ForbiddenException();
    }

    private async Task<T> GetOrCreateDocumentAsync<T>(Guid applicantUserId, CancellationToken cancellationToken)
        where T : ApplicantDocument, new()
    {
        var document = await dbContext.Documents
            .OfType<T>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == applicantUserId, cancellationToken);

        if (document is not null) return document;

        document = new T { ApplicantUserId = applicantUserId };
        dbContext.Documents.Add(document);
        await dbContext.SaveChangesAsync(cancellationToken);
        return document;
    }

    private async Task<DocumentScanDto> UploadScanAsync(ApplicantDocument document, IFormFile file, CancellationToken cancellationToken)
    {
        ValidateFile(file);

        if (document.Scan is not null)
        {
            await fileStorage.DeleteAsync(document.Scan.StorageKey, cancellationToken);
            dbContext.Scans.Remove(document.Scan);
        }

        var scanId = Guid.NewGuid();
        var storageKey = fileStorage.BuildStorageKey(document.ApplicantUserId, document.DocumentKind, scanId, file.FileName);

        await using var stream = file.OpenReadStream();
        await fileStorage.UploadAsync(storageKey, stream, file.ContentType, cancellationToken);

        var scan = new DocumentScan
        {
            Id = scanId,
            DocumentId = document.Id,
            StorageKey = storageKey,
            FileName = file.FileName,
            ContentType = file.ContentType,
            SizeBytes = file.Length
        };

        document.Scan = scan;
        dbContext.Scans.Add(scan);
        document.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapScan(scan);
    }

    private async Task<(Stream, string, string)> DownloadScanAsync(DocumentScan? scan)
    {
        if (scan is null)
            throw new EntityNotFoundException("Scan", "document");
        var stream = await fileStorage.DownloadAsync(scan.StorageKey);
        return (stream, scan.ContentType, scan.FileName);
    }

    private async Task DeleteScanAsync(ApplicantDocument document, CancellationToken cancellationToken)
    {
        if (document.Scan is null)
            throw new EntityNotFoundException("Scan", document.Id);

        await fileStorage.DeleteAsync(document.Scan.StorageKey, cancellationToken);
        dbContext.Scans.Remove(document.Scan);
        document.Scan = null;
        document.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void ValidateFile(IFormFile file)
    {
        var options = storageOptions.Value;
        if (file.Length == 0)
            throw new ValidationException("File is empty");
        if (file.Length > options.MaxFileSizeBytes)
            throw new ValidationException($"File size exceeds {options.MaxFileSizeBytes} bytes");
        if (!options.AllowedContentTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
            throw new ValidationException($"Content type {file.ContentType} is not allowed");
    }

    private static PassportDocumentDto MapPassport(PassportDocument d) => new()
    {
        Id = d.Id,
        Series = d.Series,
        Number = d.Number,
        IssuedBy = d.IssuedBy,
        IssueDate = d.IssueDate,
        DepartmentCode = d.DepartmentCode,
        Scan = d.Scan is null ? null : MapScan(d.Scan),
        UpdatedAt = d.UpdatedAt
    };

    private static EducationDocumentDto MapEducation(EducationDocument d) => new()
    {
        Id = d.Id,
        InstitutionName = d.InstitutionName,
        GraduationYear = d.GraduationYear,
        EducationDocumentTypeId = d.EducationDocumentTypeId,
        EducationDocumentTypeName = d.EducationDocumentTypeName,
        EducationLevelId = d.EducationLevelId,
        Scan = d.Scan is null ? null : MapScan(d.Scan),
        UpdatedAt = d.UpdatedAt
    };

    private static DocumentScanDto MapScan(DocumentScan s) => new()
    {
        Id = s.Id,
        FileName = s.FileName,
        ContentType = s.ContentType,
        SizeBytes = s.SizeBytes,
        UploadedAt = s.UploadedAt
    };
}
