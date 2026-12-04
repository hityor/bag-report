namespace bar_report_backend.Data.Entities;

public sealed record AttachmentRef
{
    public required string FileName { get; init; }
    public required string MediaType { get; init; }
    public int SizeBytes { get; init; }
    public required Uri Uri { get; init; }
}
