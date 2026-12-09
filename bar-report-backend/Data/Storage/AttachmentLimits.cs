namespace bar_report_backend.Data.Storage;

public static class AttachmentLimits
{
    public const int MaxFileSize = 20 * 1024 * 1024;
    public const long MaxRequestSize = MaxFileSize + 64 * 1024;
}
