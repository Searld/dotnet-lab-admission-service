namespace AdmissionService.FileService.Options;

public class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Local — файлы на диске; S3 — AWS S3 или MinIO.</summary>
    public string Provider { get; set; } = "Local";

    public string BucketName { get; set; } = "admission-documents";
    public string? ServiceUrl { get; set; }
    public string? AccessKey { get; set; }
    public string? SecretKey { get; set; }
    public string Region { get; set; } = "us-east-1";
    public string LocalRootPath { get; set; } = "./uploads";
    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;
    public string[] AllowedContentTypes { get; set; } =
    [
        "application/pdf",
        "image/jpeg",
        "image/png",
        "image/webp"
    ];
}
