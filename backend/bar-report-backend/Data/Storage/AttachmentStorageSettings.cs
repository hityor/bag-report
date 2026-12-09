namespace bar_report_backend.Data.Storage;

public sealed record AttachmentStorageSettings(long QuotaBytes, TimeSpan UploadLifetime)
{
    public const int MaxFileBytes = 1024 * 1024;
    public const long DefaultQuotaBytes = 512L * MaxFileBytes;
    public const int DefaultLifetimeHours = 24;
}
