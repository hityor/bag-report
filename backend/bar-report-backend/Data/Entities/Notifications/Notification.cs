namespace bar_report_backend.Data.Entities;

public sealed class Notification
{
    private Guid id;
    private Guid recipientId;
    private Guid ticketId;
    private EventType type;
    private string title = null!;
    private string body = null!;
    private DateTime createdAt;
    private DateTime? readAt = null;
    private Guid? targetCommentId;
    private Guid? targetEventId;

    private Notification() { }

    public Notification(Guid id, Guid recipientId, Guid ticketId, EventType type, string title, string body,
        DateTime createdAt, Guid? targetCommentId = null, Guid? targetEventId = null)
    {
        this.id = id;
        this.recipientId = recipientId;
        this.ticketId = ticketId;
        this.type = type;
        this.title = title;
        this.body = body;
        this.createdAt = createdAt;
        this.targetCommentId = targetCommentId;
        this.targetEventId = targetEventId;
    }

    public Guid Id => id;
    public Guid RecipientId => recipientId;
    public Guid TicketId => ticketId;
    public EventType Type => type;
    public string Title => title;
    public string Body => body;
    public DateTime CreatedAt => createdAt;
    public DateTime? ReadAt => readAt;
    public Guid? TargetCommentId => targetCommentId;
    public Guid? TargetEventId => targetEventId;

    internal void EnsureCreatedAt(DateTime value)
    {
        if (createdAt == default) createdAt = value;
    }
}
