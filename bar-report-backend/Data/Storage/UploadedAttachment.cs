using bar_report_backend.Data.Entities;

namespace bar_report_backend.Data.Storage;

public sealed class UploadedAttachment
{
    public Guid Id { get; set; }
    public Guid UploadedById { get; set; }
    public required string FileName { get; set; }
    public required string MediaType { get; set; }
    public int SizeBytes { get; set; }

    public AttachmentRef ToReference() => new()
    {
        FileName = FileName, MediaType = MediaType, SizeBytes = SizeBytes, Uri = AttachmentUris.For(Id)
    };
}

public sealed record AttachmentUse(Guid TicketId, bool IsComment);
