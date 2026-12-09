namespace bar_report_backend.Data.Entities;

public sealed class Comment
{
    public Guid Id { get; set; }
    public Employee Author { get; set; } = null!;
    public Employee? Recipient { get; set; }
    public Guid? ReplyToId { get; set; }
    public required string Body { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<AttachmentRef> Attachments { get; set; } = [];
}
