using AdmissionService.FileService.DTOs;

namespace AdmissionService.FileService.Abstractions;

public interface IDocumentService
{
    Task<PassportDocumentDto?> GetPassportAsync(DocumentContext ctx, CancellationToken cancellationToken = default);
    Task<PassportDocumentDto> UpsertPassportAsync(DocumentContext ctx, UpsertPassportRequest request, CancellationToken cancellationToken = default);
    Task<DocumentScanDto> UploadPassportScanAsync(DocumentContext ctx, IFormFile file, CancellationToken cancellationToken = default);
    Task<(Stream Stream, string ContentType, string FileName)> DownloadPassportScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default);
    Task DeletePassportScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default);

    Task<EducationDocumentDto?> GetEducationDocumentAsync(DocumentContext ctx, CancellationToken cancellationToken = default);
    Task<EducationDocumentDto> UpsertEducationDocumentAsync(DocumentContext ctx, UpsertEducationDocumentRequest request, CancellationToken cancellationToken = default);
    Task<DocumentScanDto> UploadEducationScanAsync(DocumentContext ctx, IFormFile file, CancellationToken cancellationToken = default);
    Task<(Stream Stream, string ContentType, string FileName)> DownloadEducationScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default);
    Task DeleteEducationScanAsync(DocumentContext ctx, CancellationToken cancellationToken = default);
}
