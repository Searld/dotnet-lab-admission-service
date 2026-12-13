using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using AdmissionService.FileService.Entities;
using AdmissionService.FileService.Options;
using Microsoft.Extensions.Options;

namespace AdmissionService.FileService.Storage;

public class S3FileStorage : IFileStorage, IDisposable
{
    private readonly StorageOptions _options;
    private readonly IAmazonS3 _s3Client;

    public S3FileStorage(IOptions<StorageOptions> options)
    {
        _options = options.Value;

        var config = new AmazonS3Config
        {
            ForcePathStyle = true
        };

        if (!string.IsNullOrWhiteSpace(_options.ServiceUrl))
        {
            config.ServiceURL = _options.ServiceUrl;
            config.AuthenticationRegion = _options.Region;
        }
        else
        {
            config.RegionEndpoint = RegionEndpoint.GetBySystemName(_options.Region);
        }

        _s3Client = new AmazonS3Client(_options.AccessKey, _options.SecretKey, config);
        EnsureBucketExistsAsync().GetAwaiter().GetResult();
    }

    public async Task<string> UploadAsync(string storageKey, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        var request = new PutObjectRequest
        {
            BucketName = _options.BucketName,
            Key = storageKey,
            InputStream = content,
            ContentType = contentType
        };

        await _s3Client.PutObjectAsync(request, cancellationToken);
        return storageKey;
    }

    public async Task<Stream> DownloadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var response = await _s3Client.GetObjectAsync(_options.BucketName, storageKey, cancellationToken);
        var memory = new MemoryStream();
        await response.ResponseStream.CopyToAsync(memory, cancellationToken);
        memory.Position = 0;
        return memory;
    }

    public async Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        await _s3Client.DeleteObjectAsync(_options.BucketName, storageKey, cancellationToken);
    }

    public string BuildStorageKey(Guid applicantUserId, DocumentKind kind, Guid fileId, string fileName)
    {
        var safeName = Path.GetFileName(fileName);
        return $"{applicantUserId}/{kind}/{fileId}/{safeName}";
    }

    private async Task EnsureBucketExistsAsync()
    {
        try
        {
            await _s3Client.PutBucketAsync(_options.BucketName);
        }
        catch (AmazonS3Exception ex) when (ex.ErrorCode is "BucketAlreadyOwnedByYou" or "BucketAlreadyExists")
        {
        }
    }

    public void Dispose() => _s3Client.Dispose();
}
