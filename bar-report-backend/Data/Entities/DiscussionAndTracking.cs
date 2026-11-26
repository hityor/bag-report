namespace bar_report_backend.Data.Entities;

public sealed class Comment
{
    public Guid Id { get; set; }
    public Guid BugTicketId { get; set; }
    public BugTicket BugTicket { get; set; } = null!;
    public Guid AuthorId { get; set; }
    public Employee Author { get; set; } = null!;
    public Guid? RecipientId { get; set; }
    public Employee? Recipient { get; set; }
    public Guid? ReplyToId { get; set; }
    public Comment? ReplyTo { get; set; }
    public required string Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<AttachmentRef> Attachments { get; set; } = [];
}

public sealed class AttachmentRef
{
    public Guid Id { get; set; }
    public required string FileName { get; set; }
    public required string MediaType { get; set; }
    public long SizeBytes { get; set; }
    public required string Uri { get; set; }
    public Guid? BugTicketId { get; set; }
    public BugTicket? BugTicket { get; set; }
    public Guid? CommentId { get; set; }
    public Comment? Comment { get; set; }
    public Guid? VerificationId { get; set; }
    public Verification? Verification { get; set; }
}

public sealed class TicketEvent
{
    public Guid Id { get; set; }
    public Guid BugTicketId { get; set; }
    public BugTicket BugTicket { get; set; } = null!;
    public EventType Type { get; set; }
    public Guid ActorId { get; set; }
    public Employee Actor { get; set; } = null!;
    public DateTimeOffset OccurredAt { get; set; }
    public required string ChangesJson { get; set; }
}

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid RecipientId { get; set; }
    public Employee Recipient { get; set; } = null!;
    public Guid BugTicketId { get; set; }
    public BugTicket BugTicket { get; set; } = null!;
    public EventType Type { get; set; }
    public required string Title { get; set; }
    public required string Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public Guid? TargetCommentId { get; set; }
    public Comment? TargetComment { get; set; }
    public Guid? TargetEventId { get; set; }
    public TicketEvent? TargetEvent { get; set; }
}
