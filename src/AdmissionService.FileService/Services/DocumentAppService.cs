using AdmissionService.Shared;
using AdmissionService.FileService.Abstractions;
using AdmissionService.FileService.Data;
using AdmissionService.FileService.DTOs;
using AdmissionService.FileService.Entities;
using AdmissionService.FileService.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace AdmissionService.FileService.Services;

public class DocumentAppService(
    FileServiceDbContext dbContext,
    DocumentScanService scans) : IDocumentService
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
        return await scans.UploadScanAsync(document, file, cancellationToken);
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> DownloadPassportScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<PassportDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("PassportDocument", ctx.ApplicantUserId);
        return await scans.DownloadScanAsync(document.Scan);
    }

    public async Task DeletePassportScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<PassportDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("PassportDocument", ctx.ApplicantUserId);
        await scans.DeleteScanAsync(document, cancellationToken);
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
        return await scans.UploadScanAsync(document, file, cancellationToken);
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> DownloadEducationScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<EducationDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("EducationDocument", ctx.ApplicantUserId);
        return await scans.DownloadScanAsync(document.Scan);
    }

    public async Task DeleteEducationScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default)
    {
        EnsureCanAccess(ctx);
        var document = await dbContext.Documents
            .OfType<EducationDocument>()
            .Include(d => d.Scan)
            .FirstOrDefaultAsync(d => d.ApplicantUserId == ctx.ApplicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("EducationDocument", ctx.ApplicantUserId);
        await scans.DeleteScanAsync(document, cancellationToken);
    }

    private static void EnsureCanAccess(DocumentContext ctx)
    {
        if (ctx.Role == ActorRole.Applicant && ctx.ApplicantUserId != ctx.CurrentUserId)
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

    private static PassportDocumentDto MapPassport(PassportDocument d) => new()
    {
        Id = d.Id,
        Series = d.Series,
        Number = d.Number,
        IssuedBy = d.IssuedBy,
        IssueDate = d.IssueDate,
        DepartmentCode = d.DepartmentCode,
        Scan = d.Scan is null ? null : DocumentScanService.MapScan(d.Scan),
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
        Scan = d.Scan is null ? null : DocumentScanService.MapScan(d.Scan),
        UpdatedAt = d.UpdatedAt
    };
}
