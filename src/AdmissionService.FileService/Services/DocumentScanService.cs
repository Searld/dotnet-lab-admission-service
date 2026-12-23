using AdmissionService.FileService.Data;
using AdmissionService.FileService.DTOs;
using AdmissionService.FileService.Entities;
using AdmissionService.FileService.Exceptions;
using AdmissionService.FileService.Options;
using AdmissionService.FileService.Storage;
using Microsoft.Extensions.Options;

namespace AdmissionService.FileService.Services;

public class DocumentScanService(
    FileServiceDbContext dbContext,
    IFileStorage fileStorage,
    IOptions<StorageOptions> storageOptions)
{
    public async Task<DocumentScanDto> UploadScanAsync(ApplicantDocument document, IFormFile file, CancellationToken cancellationToken)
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

        document.AttachScan(scan);
        dbContext.Scans.Add(scan);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapScan(scan);
    }

    public async Task<(Stream, string, string)> DownloadScanAsync(DocumentScan? scan)
    {
        if (scan is null)
            throw new EntityNotFoundException("Scan", "document");
        var stream = await fileStorage.DownloadAsync(scan.StorageKey);
        return (stream, scan.ContentType, scan.FileName);
    }

    public async Task DeleteScanAsync(ApplicantDocument document, CancellationToken cancellationToken)
    {
        if (document.Scan is null)
            throw new EntityNotFoundException("Scan", document.Id);

        await fileStorage.DeleteAsync(document.Scan.StorageKey, cancellationToken);
        dbContext.Scans.Remove(document.Scan);
        document.RemoveScan();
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

    internal static DocumentScanDto MapScan(DocumentScan s) => new()
    {
        Id = s.Id,
        FileName = s.FileName,
        ContentType = s.ContentType,
        SizeBytes = s.SizeBytes,
        UploadedAt = s.UploadedAt
    };
}
