namespace bar_report_backend.Data.Entities;

public sealed class AttachmentUpload
{
    public Guid Id { get; init; }
    public Guid UploaderId { get; init; }
    public Guid SoftwareId { get; init; }
    public Guid? TicketId { get; set; }
    public bool DiscussionOnly { get; set; }
    public DateTimeOffset ExpiresAt { get; init; }
    public required string FileName { get; init; }
    public required string MediaType { get; init; }
    public int SizeBytes { get; init; }

    public AttachmentRef ToReference() => new()
    {
        Uri = ReferenceUri(Id), FileName = FileName, MediaType = MediaType, SizeBytes = SizeBytes
    };

    public static Uri ReferenceUri(Guid id) => new($"attachments/{id:N}", UriKind.Relative);

    public static bool TryGetId(Uri? uri, out Guid id)
    {
        id = default;
        const string prefix = "attachments/";
        return uri is { IsAbsoluteUri: false } && uri.OriginalString.StartsWith(prefix, StringComparison.Ordinal)
            && Guid.TryParseExact(uri.OriginalString[prefix.Length..], "N", out id)
            && uri.OriginalString == ReferenceUri(id).OriginalString;
    }
}
