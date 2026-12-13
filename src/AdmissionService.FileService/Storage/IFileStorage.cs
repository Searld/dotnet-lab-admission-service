using AdmissionService.FileService.Entities;

namespace AdmissionService.FileService.Storage;

public interface IFileStorage
{
    Task<string> UploadAsync(string storageKey, Stream content, string contentType, CancellationToken cancellationToken = default);
    Task<Stream> DownloadAsync(string storageKey, CancellationToken cancellationToken = default);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
    string BuildStorageKey(Guid applicantUserId, DocumentKind kind, Guid fileId, string fileName);
}
